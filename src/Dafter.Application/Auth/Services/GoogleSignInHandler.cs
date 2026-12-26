using Dafter.Application.Abstractions;
using Dafter.Application.Auth.Interfaces;
using Dafter.Application.Common;
using Dafter.Domain.Auth;
using Dafter.Domain.Common;
using Dafter.Domain.Members;
using Dafter.Domain.Notifications;

namespace Dafter.Application.Auth;

/// <summary>
/// Google sign-in. The ID token is already verified before this runs - signature, issuer,
/// audience and expiry are checked by the Google bearer scheme - so all that is left is
/// deciding what the account is. A new Google account skips the email code (Google proved
/// the address) but still stops at the admin, exactly like the email signup path.
/// </summary>
public sealed class GoogleSignInHandler(IUnitOfWork unitOfWork, ITokenIssuer tokens, IClock clock, ICacheService cache) : IGoogleSignInHandler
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

        var refresh = tokens.CreateRefreshToken();
        var pair = tokens.Issue(member.Id, member.Email, member.Role.ToString(), refresh);

        await unitOfWork.Auth.AddRefreshTokenAsync(
            new RefreshToken(Guid.NewGuid(), member.Id, tokens.HashRefreshToken(refresh), now, pair.RefreshExpiresAt), ct);
        member.RecordLogin(now);
        unitOfWork.Members.Update(member);
        await unitOfWork.SaveChangesAsync(ct);
        await cache.RemoveAsync(CacheKeys.MemberProfile(member.Id), ct);

        var session = new AuthResponse(AuthRules.ToProfile(member), pair.AccessToken, pair.AccessExpiresAt,
            pair.RefreshToken, pair.RefreshExpiresAt);
        return Result<GoogleSignInOutcome>.Ok(new GoogleSignInOutcome(session, member.Id, created));
    }
}
