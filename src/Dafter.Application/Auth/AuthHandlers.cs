using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain;
using Dafter.Domain.Auth;
using Dafter.Domain.Members;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Auth;

internal static class AuthRules
{
    public const int MinPasswordLength = 8;
    public static readonly TimeSpan OtpLifetime = TimeSpan.FromMinutes(10);

    public static Error? ValidateEmail(string email) =>
        string.IsNullOrWhiteSpace(email) || !email.Contains('@') || email.Length > 254
            ? Error.Of("auth.invalid_email", "Enter a valid email address.")
            : null;

    public static Error? ValidatePassword(string password) =>
        string.IsNullOrWhiteSpace(password) || password.Length < MinPasswordLength
            ? Error.Of("auth.weak_password", $"The password must be at least {MinPasswordLength} characters.")
            : null;

    public static string Normalize(string email) => email.Trim().ToLowerInvariant();

    public static MemberProfile ToProfile(Member m) =>
        new(m.Id, m.FullName, m.Email, m.Phone, m.Role, m.Status, m.IsEmailVerified, m.CreatedAt);
}

/// <summary>
/// Signup. The account is created inactive and unverified; the code proves the address,
/// the admin's activation unlocks the site. Two separate gates, neither skippable.
/// </summary>
public sealed class RegisterHandler(IAppDbContext db, IPasswordHasher hasher, IOtpService otp, IEmailSender email, IClock clock)
{
    public async Task<Result<RegisterResponse>> HandleAsync(RegisterRequest request, string? ip, CancellationToken ct)
    {
        if (AuthRules.ValidateEmail(request.Email) is { } emailError) return Result<RegisterResponse>.Fail(emailError.Code, emailError.Message);
        if (AuthRules.ValidatePassword(request.Password) is { } passwordError) return Result<RegisterResponse>.Fail(passwordError.Code, passwordError.Message);
        if (string.IsNullOrWhiteSpace(request.FullName)) return Result<RegisterResponse>.Fail("auth.name_required", "Enter your name.");

        var normalized = AuthRules.Normalize(request.Email);
        var exists = await db.Members.AnyAsync(m => m.Email == normalized, ct);
        if (exists) return Result<RegisterResponse>.Fail("auth.email_taken", "This email already has an account. Sign in or reset the password.");

        var now = clock.UtcNow;
        var member = Member.Register(request.FullName, normalized, hasher.Hash(request.Password), now);
        member.SetPhone(request.Phone);
        db.Members.Add(member);

        var (code, hash) = otp.Generate();
        var binding = Guid.NewGuid().ToString("N");
        db.OtpCodes.Add(new OtpCode(Guid.NewGuid(), normalized, OtpPurpose.SignupVerification, hash, binding, now, now + AuthRules.OtpLifetime, ip));

        await db.SaveChangesAsync(ct);
        await email.SendAsync(normalized, "كود تفعيل حسابك في دفتر العيلة",
            $"كودك هو {code}. صالح لمدة ١٠ دقايق، وبيتستخدم مرة واحدة.", ct);

        return Result<RegisterResponse>.Ok(new RegisterResponse(member.Id, binding,
            "Account created. Check your email for the code, then the admin will activate you."));
    }
}

public sealed class VerifyEmailHandler(IAppDbContext db, IOtpService otp, IClock clock)
{
    public async Task<Result<MemberProfile>> HandleAsync(VerifyEmailRequest request, CancellationToken ct)
    {
        var normalized = AuthRules.Normalize(request.Email);
        var now = clock.UtcNow;

        var code = await db.OtpCodes
            .Where(o => o.Email == normalized && o.Purpose == OtpPurpose.SignupVerification && o.BindingId == request.OtpBindingId && o.ConsumedAt == null)
            .OrderByDescending(o => o.CreatedAt)
            .FirstOrDefaultAsync(ct);

        if (code is null) return Result<MemberProfile>.Fail("otp.not_found", "Request a new code.");
        if (!code.IsUsable(now)) return Result<MemberProfile>.Fail("otp.expired", "This code has expired or used up its attempts. Request a new one.");
        if (!otp.Matches(request.Code, code.CodeHash))
        {
            code.RegisterFailedAttempt();
            await db.SaveChangesAsync(ct);
            return Result<MemberProfile>.Fail("otp.invalid", "The code is wrong.");
        }

        var member = await db.Members.FirstOrDefaultAsync(m => m.Email == normalized, ct);
        if (member is null) return Result<MemberProfile>.Fail("auth.not_found", "No account for this email.");

        code.Consume(now);
        member.MarkEmailVerified(now);
        await db.SaveChangesAsync(ct);

        // The admin is the only one who can let them in, so the admin is told.
        await Dafter.Application.Notifications.Notifier.ToAdminsAsync(db, clock,
            Dafter.Domain.Notifications.NotificationKind.MemberPending, "admin",
            $"{member.FullName} مستني تفعيل", member.Email, member.Id, ct);

        return Result<MemberProfile>.Ok(AuthRules.ToProfile(member));
    }
}

public sealed class LoginHandler(IAppDbContext db, IPasswordHasher hasher, ITokenIssuer tokens, IClock clock, ICacheService cache)
{
    public async Task<Result<AuthResponse>> HandleAsync(LoginRequest request, CancellationToken ct)
    {
        var normalized = AuthRules.Normalize(request.Email);
        var member = await db.Members.FirstOrDefaultAsync(m => m.Email == normalized, ct);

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

        var now = clock.UtcNow;
        var refresh = tokens.CreateRefreshToken();
        var pair = tokens.Issue(member.Id, member.Email, member.Role.ToString(), refresh);

        db.RefreshTokens.Add(new RefreshToken(Guid.NewGuid(), member.Id, tokens.HashRefreshToken(refresh), now, pair.RefreshExpiresAt));
        member.RecordLogin(now);
        await db.SaveChangesAsync(ct);
        await cache.RemoveAsync(CacheKeys.MemberProfile(member.Id), ct);

        return Result<AuthResponse>.Ok(new AuthResponse(AuthRules.ToProfile(member), pair.AccessToken, pair.AccessExpiresAt, pair.RefreshToken, pair.RefreshExpiresAt));
    }
}

/// <summary>
/// Rotation with replay detection: a refresh token that comes back after it was already
/// replaced means the value leaked, so the whole chain is revoked instead of re-issued.
/// </summary>
public sealed class RefreshHandler(IAppDbContext db, ITokenIssuer tokens, IClock clock)
{
    public async Task<Result<AuthResponse>> HandleAsync(string refreshToken, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(refreshToken)) return Result<AuthResponse>.Fail("auth.refresh_missing", "No refresh token.");
        var hash = tokens.HashRefreshToken(refreshToken);
        var now = clock.UtcNow;

        var stored = await db.RefreshTokens.FirstOrDefaultAsync(r => r.TokenHash == hash, ct);
        if (stored is null) return Result<AuthResponse>.Fail("auth.refresh_invalid", "Sign in again.");

        var member = await db.Members.FirstOrDefaultAsync(m => m.Id == stored.MemberId, ct);
        if (member is null || !member.IsActive) return Result<AuthResponse>.Fail("auth.refresh_invalid", "Sign in again.");

        if (!stored.IsActive(now))
        {
            var chain = await db.RefreshTokens.Where(r => r.MemberId == member.Id && r.RevokedAt == null).ToListAsync(ct);
            foreach (var token in chain) token.Revoke(now);
            await db.SaveChangesAsync(ct);
            return Result<AuthResponse>.Fail("auth.refresh_replayed", "Sign in again.");
        }

        var next = tokens.CreateRefreshToken();
        var pair = tokens.Issue(member.Id, member.Email, member.Role.ToString(), next);
        stored.Revoke(now, tokens.HashRefreshToken(next));
        db.RefreshTokens.Add(new RefreshToken(Guid.NewGuid(), member.Id, tokens.HashRefreshToken(next), now, pair.RefreshExpiresAt));
        await db.SaveChangesAsync(ct);

        return Result<AuthResponse>.Ok(new AuthResponse(AuthRules.ToProfile(member), pair.AccessToken, pair.AccessExpiresAt, pair.RefreshToken, pair.RefreshExpiresAt));
    }
}

public sealed class ForgotPasswordHandler(IAppDbContext db, IOtpService otp, IEmailSender email, IClock clock)
{
    /// <summary>
    /// Returns a binding id either way. The response shape must not reveal whether the
    /// address has an account, and the client needs a binding to complete the reset.
    /// </summary>
    public async Task<Result<string>> HandleAsync(ForgotPasswordRequest request, string? ip, CancellationToken ct)
    {
        var normalized = AuthRules.Normalize(request.Email);
        var binding = Guid.NewGuid().ToString("N");
        var member = await db.Members.FirstOrDefaultAsync(m => m.Email == normalized, ct);

        if (member is null) return Result<string>.Ok(binding);

        var now = clock.UtcNow;
        var (code, hash) = otp.Generate();
        db.OtpCodes.Add(new OtpCode(Guid.NewGuid(), normalized, OtpPurpose.PasswordReset, hash, binding, now, now + AuthRules.OtpLifetime, ip));
        await db.SaveChangesAsync(ct);
        await email.SendAsync(normalized, "كود استعادة الباسورد", $"كودك هو {code}. صالح لمدة ١٠ دقايق.", ct);

        return Result<string>.Ok(binding);
    }
}

public sealed class ResetPasswordHandler(IAppDbContext db, IOtpService otp, IPasswordHasher hasher, IClock clock)
{
    public async Task<Result<bool>> HandleAsync(ResetPasswordRequest request, CancellationToken ct)
    {
        if (AuthRules.ValidatePassword(request.NewPassword) is { } weak) return Result<bool>.Fail(weak.Code, weak.Message);

        var normalized = AuthRules.Normalize(request.Email);
        var now = clock.UtcNow;

        var code = await db.OtpCodes
            .Where(o => o.Email == normalized && o.Purpose == OtpPurpose.PasswordReset && o.BindingId == request.OtpBindingId && o.ConsumedAt == null)
            .OrderByDescending(o => o.CreatedAt)
            .FirstOrDefaultAsync(ct);

        if (code is null) return Result<bool>.Fail("otp.not_found", "Request a new code.");
        if (!code.IsUsable(now)) return Result<bool>.Fail("otp.expired", "This code has expired. Request a new one.");
        if (!otp.Matches(request.Code, code.CodeHash))
        {
            code.RegisterFailedAttempt();
            await db.SaveChangesAsync(ct);
            return Result<bool>.Fail("otp.invalid", "The code is wrong.");
        }

        var member = await db.Members.FirstOrDefaultAsync(m => m.Email == normalized, ct);
        if (member is null) return Result<bool>.Fail("auth.not_found", "No account for this email.");

        code.Consume(now);
        member.ChangePassword(hasher.Hash(request.NewPassword));
        var active = await db.RefreshTokens.Where(r => r.MemberId == member.Id && r.RevokedAt == null).ToListAsync(ct);
        foreach (var token in active) token.Revoke(now);
        await db.SaveChangesAsync(ct);

        return Result<bool>.Ok(true);
    }
}

public sealed class ActivateMemberHandler(IAppDbContext db, IClock clock, ICacheService cache)
{
    public async Task<Result<MemberProfile>> HandleAsync(Guid memberId, Guid actorId, CancellationToken ct)
    {
        var member = await db.Members.FirstOrDefaultAsync(m => m.Id == memberId, ct);
        if (member is null) return Result<MemberProfile>.Fail("member.not_found", "No such member.");

        try
        {
            member.Activate(actorId, clock.UtcNow);
        }
        catch (DomainException ex)
        {
            return Result<MemberProfile>.Fail(ex.Code, ex.Message);
        }

        await db.SaveChangesAsync(ct);

        // The bell entry that said «مستني تفعيل» is done with, now that they are in.
        await Dafter.Application.Admin.RemoveMemberHandler.ClearPendingNotificationsAsync(db, member.Id, ct);
        await db.SaveChangesAsync(ct);

        await cache.RemoveAsync(CacheKeys.MemberProfile(member.Id), ct);
        return Result<MemberProfile>.Ok(AuthRules.ToProfile(member));
    }
}

public static class CacheKeys
{
    public static string MemberProfile(Guid id) => $"member:profile:{id:N}";
}

/// <summary>A hot read: every authorized request resolves the caller's profile, so it is cached.</summary>
public sealed class MemberProfileReader(IAppDbContext db, ICacheService cache)
{
    public Task<MemberProfile?> GetAsync(Guid memberId, CancellationToken ct) =>
        cache.GetOrCreateAsync(CacheKeys.MemberProfile(memberId), async token =>
        {
            var member = await db.Members.AsNoTracking().FirstOrDefaultAsync(m => m.Id == memberId, token);
            return member is null ? null : AuthRules.ToProfile(member);
        }, TimeSpan.FromMinutes(5), ct);
}

/// <summary>
/// Google sign-in. The ID token is already verified before this runs - signature, issuer,
/// audience and expiry are checked by the Google bearer scheme - so all that is left is
/// deciding what the account is. A new Google account skips the email code (Google proved
/// the address) but still stops at the admin, exactly like the email signup path.
/// </summary>
public sealed class GoogleSignInHandler(IAppDbContext db, ITokenIssuer tokens, IClock clock, ICacheService cache)
{
    public async Task<Result<GoogleSignInOutcome>> HandleAsync(GoogleSignInRequest request, CancellationToken ct)
    {
        if (AuthRules.ValidateEmail(request.Email) is { } emailError)
            return Result<GoogleSignInOutcome>.Fail(emailError.Code, emailError.Message);

        if (!request.EmailVerified)
            return Result<GoogleSignInOutcome>.Fail("auth.google_email_unverified",
                "Google did not confirm this address, so it cannot sign in here.");

        var normalized = AuthRules.Normalize(request.Email);
        var now = clock.UtcNow;
        var member = await db.Members.FirstOrDefaultAsync(m => m.Email == normalized, ct);
        var created = false;
        var verifiedNow = false;

        if (member is null)
        {
            var name = string.IsNullOrWhiteSpace(request.FullName) ? normalized.Split('@')[0] : request.FullName!;
            member = Member.RegisterWithGoogle(name, normalized, now);
            db.Members.Add(member);
            created = true;
        }
        else if (!member.IsEmailVerified)
        {
            // Google just proved the address the email path would have sent a code for.
            member.MarkEmailVerified(now);
            verifiedNow = true;
        }

        if (!member.IsActive)
        {
            await db.SaveChangesAsync(ct);

            // The admin is the only one who can let them in, so the admin is told.
            if (created || verifiedNow)
                await Dafter.Application.Notifications.Notifier.ToAdminsAsync(db, clock,
                    Dafter.Domain.Notifications.NotificationKind.MemberPending, "admin",
                    $"{member.FullName} مستني تفعيل", member.Email, member.Id, ct);

            return Result<GoogleSignInOutcome>.Ok(new GoogleSignInOutcome(null, member.Id, created));
        }

        var refresh = tokens.CreateRefreshToken();
        var pair = tokens.Issue(member.Id, member.Email, member.Role.ToString(), refresh);

        db.RefreshTokens.Add(new RefreshToken(Guid.NewGuid(), member.Id, tokens.HashRefreshToken(refresh), now, pair.RefreshExpiresAt));
        member.RecordLogin(now);
        await db.SaveChangesAsync(ct);
        await cache.RemoveAsync(CacheKeys.MemberProfile(member.Id), ct);

        var session = new AuthResponse(AuthRules.ToProfile(member), pair.AccessToken, pair.AccessExpiresAt,
            pair.RefreshToken, pair.RefreshExpiresAt);
        return Result<GoogleSignInOutcome>.Ok(new GoogleSignInOutcome(session, member.Id, created));
    }
}
