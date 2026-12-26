using Dafter.Application.Abstractions;
using Dafter.Application.Auth.Interfaces;
using Dafter.Application.Common;
using Dafter.Domain.Auth;
using Dafter.Domain.Common;
using Dafter.Domain.Members;

namespace Dafter.Application.Auth;

public sealed class LoginHandler(IUnitOfWork unitOfWork, IPasswordHasher hasher, ITokenIssuer tokens, IClock clock, ICacheService cache) : ILoginHandler
{
    public async Task<Result<AuthResponse>> HandleAsync(LoginRequest request, CancellationToken ct)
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

        var now = clock.UtcNow;
        var refresh = tokens.CreateRefreshToken();
        var pair = tokens.Issue(member.Id, member.Email, member.Role.ToString(), refresh);

        await unitOfWork.Auth.AddRefreshTokenAsync(
            new RefreshToken(Guid.NewGuid(), member.Id, tokens.HashRefreshToken(refresh), now, pair.RefreshExpiresAt), ct);
        member.RecordLogin(now);
        unitOfWork.Members.Update(member);
        await unitOfWork.SaveChangesAsync(ct);
        await cache.RemoveAsync(CacheKeys.MemberProfile(member.Id), ct);

        return Result<AuthResponse>.Ok(new AuthResponse(AuthRules.ToProfile(member), pair.AccessToken, pair.AccessExpiresAt, pair.RefreshToken, pair.RefreshExpiresAt));
    }
}
