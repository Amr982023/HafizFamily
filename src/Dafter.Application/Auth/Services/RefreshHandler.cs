using Dafter.Application.Abstractions;
using Dafter.Application.Auth.Interfaces;
using Dafter.Application.Common;
using Dafter.Domain.Auth;
using Dafter.Domain.Common;

namespace Dafter.Application.Auth;

/// <summary>
/// Rotation with replay detection: a refresh token that comes back after it was already
/// replaced means the value leaked, so the whole chain is revoked instead of re-issued.
/// </summary>
public sealed class RefreshHandler(IUnitOfWork unitOfWork, ITokenIssuer tokens, IClock clock) : IRefreshHandler
{
    public async Task<Result<AuthResponse>> HandleAsync(string refreshToken, CancellationToken ct)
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
}
