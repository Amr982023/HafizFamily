using Dafter.Application.Abstractions;
using Dafter.Application.Auth.Interfaces;
using Dafter.Application.Common;
using Dafter.Domain;
using Dafter.Domain.Auth;
using Dafter.Domain.Common;
using Dafter.Domain.Members;
using Dafter.Domain.Notifications;

namespace Dafter.Application.Auth;

/// <summary>
/// Every way in: signup and its code, login, Google, the refresh chain, the password reset, and the
/// cached profile the guard reads. One service, the unit of work, and the domain's own rules.
/// </summary>
public sealed class AuthService(
    IUnitOfWork unitOfWork,
    IPasswordHasher hasher,
    ITokenIssuer tokens,
    IOtpService otp,
    IEmailSender email,
    IClock clock,
    ICacheService cache) : IAuthService
{
    /// <summary>
    /// Signup. The account is created inactive and unverified; the code proves the address,
    /// the admin's activation unlocks the site. Two separate gates, neither skippable.
    /// </summary>
    public async Task<Result<RegisterResponse>> RegisterAsync(RegisterRequest request, string? ip, CancellationToken ct)
    {
        if (AuthRules.ValidateEmail(request.Email) is { } emailError) return Result<RegisterResponse>.Fail(emailError.Code, emailError.Message);
        if (AuthRules.ValidatePassword(request.Password) is { } passwordError) return Result<RegisterResponse>.Fail(passwordError.Code, passwordError.Message);
        if (string.IsNullOrWhiteSpace(request.FullName)) return Result<RegisterResponse>.Fail("auth.name_required", "Enter your name.");

        var normalized = AuthRules.Normalize(request.Email);
        if (await unitOfWork.Auth.EmailExistsAsync(normalized, ct))
            return Result<RegisterResponse>.Fail("auth.email_taken", "This email already has an account. Sign in or reset the password.");

        var now = clock.UtcNow;
        var member = Member.Register(request.FullName, normalized, hasher.Hash(request.Password), now);
        member.SetPhone(request.Phone);
        await unitOfWork.Auth.AddMemberAsync(member, ct);

        var (code, hash) = otp.Generate();
        var binding = Guid.NewGuid().ToString("N");
        await unitOfWork.Auth.AddOtpAsync(new OtpCode(Guid.NewGuid(), normalized, OtpPurpose.SignupVerification, hash, binding,
            now, now + AuthRules.OtpLifetime, ip), ct);

        await unitOfWork.SaveChangesAsync(ct);
        await email.SendAsync(normalized, "كود تفعيل حسابك في دفتر العيلة",
            $"كودك هو {code}. صالح لمدة ١٠ دقايق، وبيتستخدم مرة واحدة.", ct);

        return Result<RegisterResponse>.Ok(new RegisterResponse(member.Id, binding,
            "Account created. Check your email for the code, then the admin will activate you."));
    }

    public async Task<Result<MemberProfile>> VerifyEmailAsync(VerifyEmailRequest request, CancellationToken ct)
    {
        var normalized = AuthRules.Normalize(request.Email);
        var now = clock.UtcNow;

        var code = await unitOfWork.Auth.FindOtpAsync(normalized, OtpPurpose.SignupVerification, request.OtpBindingId, ct);
        if (code is null) return Result<MemberProfile>.Fail("otp.not_found", "Request a new code.");
        if (!code.IsUsable(now)) return Result<MemberProfile>.Fail("otp.expired", "This code has expired or used up its attempts. Request a new one.");
        if (!otp.Matches(request.Code, code.CodeHash))
        {
            code.RegisterFailedAttempt();
            await unitOfWork.SaveChangesAsync(ct);
            return Result<MemberProfile>.Fail("otp.invalid", "The code is wrong.");
        }

        var member = await unitOfWork.Auth.FindMemberByEmailAsync(normalized, ct);
        if (member is null) return Result<MemberProfile>.Fail("auth.not_found", "No account for this email.");

        code.Consume(now);
        member.MarkEmailVerified(now);
        unitOfWork.Members.Update(member);
        await unitOfWork.SaveChangesAsync(ct);

        // The admin is the only one who can let them in, so the admin is told.
        await Notifications.Notifier.ToAdminsAsync(unitOfWork, clock,
            NotificationKind.MemberPending, "admin",
            $"{member.FullName} مستني تفعيل", member.Email, member.Id, ct);

        return Result<MemberProfile>.Ok(AuthRules.ToProfile(member));
    }

    public async Task<Result<AuthResponse>> LoginAsync(LoginRequest request, CancellationToken ct)
    {
        var normalized = AuthRules.Normalize(request.Email);
        var member = await unitOfWork.Auth.FindMemberByEmailAsync(normalized, ct);

        // An account that only knows Google has no password here: say so instead of
        // pretending the password was wrong.
        if (member is not null && !member.HasPassword)
            return Result<AuthResponse>.Fail("auth.use_google", "This account signs in with Google. Use the Google button.");

        // Same answer for an unknown email and a wrong password: no account enumeration.
        if (member is null || !hasher.Verify(request.Password, member.PasswordHash))
            return Result<AuthResponse>.Fail("auth.invalid_credentials", "Email or password is wrong.");

        if (!member.IsEmailVerified)
            return Result<AuthResponse>.Fail("auth.email_unverified", "Confirm your email with the code we sent, then sign in.");

        if (member.Status != MemberStatus.Active)
            return Result<AuthResponse>.Fail("auth.inactive", "Your account is waiting for the admin to activate it.");

        return Result<AuthResponse>.Ok(await StartSessionAsync(member, ct));
    }

    /// <summary>
    /// Google sign-in. The ID token is already verified before this runs - signature, issuer,
    /// audience and expiry are checked by the Google bearer scheme - so all that is left is
    /// deciding what the account is. A new Google account skips the email code (Google proved
    /// the address) but still stops at the admin, exactly like the email signup path.
    /// </summary>
    public async Task<Result<GoogleSignInOutcome>> GoogleSignInAsync(GoogleSignInRequest request, CancellationToken ct)
    {
        if (AuthRules.ValidateEmail(request.Email) is { } emailError)
            return Result<GoogleSignInOutcome>.Fail(emailError.Code, emailError.Message);

        if (!request.EmailVerified)
            return Result<GoogleSignInOutcome>.Fail("auth.google_email_unverified",
                "Google did not confirm this address, so it cannot sign in here.");

        var normalized = AuthRules.Normalize(request.Email);
        var now = clock.UtcNow;
        var member = await unitOfWork.Auth.FindMemberByEmailAsync(normalized, ct);
        var created = false;
        var verifiedNow = false;

        if (member is null)
        {
            var name = string.IsNullOrWhiteSpace(request.FullName) ? normalized.Split('@')[0] : request.FullName!;
            member = Member.RegisterWithGoogle(name, normalized, now);
            await unitOfWork.Auth.AddMemberAsync(member, ct);
            created = true;
        }
        else if (!member.IsEmailVerified)
        {
            // Google just proved the address the email path would have sent a code for.
            member.MarkEmailVerified(now);
            verifiedNow = true;
            unitOfWork.Members.Update(member);
        }

        if (!member.IsActive)
        {
            await unitOfWork.SaveChangesAsync(ct);

            // The admin is the only one who can let them in, so the admin is told.
            if (created || verifiedNow)
                await Notifications.Notifier.ToAdminsAsync(unitOfWork, clock,
                    NotificationKind.MemberPending, "admin",
                    $"{member.FullName} مستني تفعيل", member.Email, member.Id, ct);

            return Result<GoogleSignInOutcome>.Ok(new GoogleSignInOutcome(null, member.Id, created));
        }

        var session = await StartSessionAsync(member, ct);
        return Result<GoogleSignInOutcome>.Ok(new GoogleSignInOutcome(session, member.Id, created));
    }

    /// <summary>
    /// Rotation with replay detection: a refresh token that comes back after it was already
    /// replaced means the value leaked, so the whole chain is revoked instead of re-issued.
    /// </summary>
    public async Task<Result<AuthResponse>> RefreshAsync(string refreshToken, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(refreshToken)) return Result<AuthResponse>.Fail("auth.refresh_missing", "No refresh token.");
        var hash = tokens.HashRefreshToken(refreshToken);
        var now = clock.UtcNow;

        var stored = await unitOfWork.Auth.FindRefreshTokenAsync(hash, ct);
        if (stored is null) return Result<AuthResponse>.Fail("auth.refresh_invalid", "Sign in again.");

        var member = await unitOfWork.Members.FindAsync(stored.MemberId, ct);
        if (member is null || !member.IsActive) return Result<AuthResponse>.Fail("auth.refresh_invalid", "Sign in again.");

        if (!stored.IsActive(now))
        {
            var chain = await unitOfWork.Auth.ActiveRefreshTokensAsync(member.Id, ct);
            foreach (var token in chain) token.Revoke(now);
            await unitOfWork.SaveChangesAsync(ct);
            return Result<AuthResponse>.Fail("auth.refresh_replayed", "Sign in again.");
        }

        var next = tokens.CreateRefreshToken();
        var pair = tokens.Issue(member.Id, member.Email, member.Role.ToString(), next);
        stored.Revoke(now, tokens.HashRefreshToken(next));
        await unitOfWork.Auth.AddRefreshTokenAsync(
            new RefreshToken(Guid.NewGuid(), member.Id, tokens.HashRefreshToken(next), now, pair.RefreshExpiresAt), ct);
        await unitOfWork.SaveChangesAsync(ct);

        return Result<AuthResponse>.Ok(new AuthResponse(AuthRules.ToProfile(member), pair.AccessToken, pair.AccessExpiresAt, pair.RefreshToken, pair.RefreshExpiresAt));
    }

    /// <summary>
    /// Returns a binding id either way. The response shape must not reveal whether the
    /// address has an account, and the client needs a binding to complete the reset.
    /// </summary>
    public async Task<Result<string>> ForgotPasswordAsync(ForgotPasswordRequest request, string? ip, CancellationToken ct)
    {
        var normalized = AuthRules.Normalize(request.Email);
        var binding = Guid.NewGuid().ToString("N");
        var member = await unitOfWork.Auth.FindMemberByEmailAsync(normalized, ct);

        if (member is null) return Result<string>.Ok(binding);

        var now = clock.UtcNow;
        var (code, hash) = otp.Generate();
        await unitOfWork.Auth.AddOtpAsync(new OtpCode(Guid.NewGuid(), normalized, OtpPurpose.PasswordReset, hash, binding,
            now, now + AuthRules.OtpLifetime, ip), ct);
        await unitOfWork.SaveChangesAsync(ct);
        await email.SendAsync(normalized, "كود استعادة الباسورد", $"كودك هو {code}. صالح لمدة ١٠ دقايق.", ct);

        return Result<string>.Ok(binding);
    }

    public async Task<Result<bool>> ResetPasswordAsync(ResetPasswordRequest request, CancellationToken ct)
    {
        if (AuthRules.ValidatePassword(request.NewPassword) is { } weak) return Result<bool>.Fail(weak.Code, weak.Message);

        var normalized = AuthRules.Normalize(request.Email);
        var now = clock.UtcNow;

        var code = await unitOfWork.Auth.FindOtpAsync(normalized, OtpPurpose.PasswordReset, request.OtpBindingId, ct);
        if (code is null) return Result<bool>.Fail("otp.not_found", "Request a new code.");
        if (!code.IsUsable(now)) return Result<bool>.Fail("otp.expired", "This code has expired. Request a new one.");
        if (!otp.Matches(request.Code, code.CodeHash))
        {
            code.RegisterFailedAttempt();
            await unitOfWork.SaveChangesAsync(ct);
            return Result<bool>.Fail("otp.invalid", "The code is wrong.");
        }

        var member = await unitOfWork.Auth.FindMemberByEmailAsync(normalized, ct);
        if (member is null) return Result<bool>.Fail("auth.not_found", "No account for this email.");

        code.Consume(now);
        member.ChangePassword(hasher.Hash(request.NewPassword));
        unitOfWork.Members.Update(member);

        var active = await unitOfWork.Auth.ActiveRefreshTokensAsync(member.Id, ct);
        foreach (var token in active) token.Revoke(now);
        await unitOfWork.SaveChangesAsync(ct);

        return Result<bool>.Ok(true);
    }

    /// <summary>A hot read: every authorized request resolves the caller's profile, so it is cached.</summary>
    public Task<MemberProfile?> ProfileAsync(Guid memberId, CancellationToken ct) =>
        cache.GetOrCreateAsync(CacheKeys.MemberProfile(memberId), async token =>
        {
            var member = await unitOfWork.Auth.ReadProfileAsync(memberId, token);
            return member is null ? null : AuthRules.ToProfile(member);
        }, TimeSpan.FromMinutes(5), ct);

    /// <summary>One place that mints a session: the token pair, the stored refresh row, and the login stamp.</summary>
    private async Task<AuthResponse> StartSessionAsync(Member member, CancellationToken ct)
    {
        var now = clock.UtcNow;
        var refresh = tokens.CreateRefreshToken();
        var pair = tokens.Issue(member.Id, member.Email, member.Role.ToString(), refresh);

        await unitOfWork.Auth.AddRefreshTokenAsync(
            new RefreshToken(Guid.NewGuid(), member.Id, tokens.HashRefreshToken(refresh), now, pair.RefreshExpiresAt), ct);
        member.RecordLogin(now);
        unitOfWork.Members.Update(member);
        await unitOfWork.SaveChangesAsync(ct);
        await cache.RemoveAsync(CacheKeys.MemberProfile(member.Id), ct);

        return new AuthResponse(AuthRules.ToProfile(member), pair.AccessToken, pair.AccessExpiresAt, pair.RefreshToken, pair.RefreshExpiresAt);
    }
}
