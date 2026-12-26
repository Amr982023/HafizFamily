using Dafter.Domain.Members;

namespace Dafter.Domain.Auth;

/// <summary>
/// The sign-in side of persistence: the account, the one-time codes, and the refresh chain.
/// Nothing here knows how a token is minted or a password hashed - that is the application's job.
/// </summary>
public interface IAuthRepository
{
    Task<Member?> FindMemberByEmailAsync(string email, CancellationToken ct);

    Task<bool> EmailExistsAsync(string email, CancellationToken ct);

    Task<Member?> ReadProfileAsync(Guid memberId, CancellationToken ct);

    Task AddMemberAsync(Member member, CancellationToken ct);

    Task AddOtpAsync(OtpCode code, CancellationToken ct);

    Task<OtpCode?> FindOtpAsync(string email, OtpPurpose purpose, string bindingId, CancellationToken ct);

    Task<RefreshToken?> FindRefreshTokenAsync(string tokenHash, CancellationToken ct);

    Task<IReadOnlyList<RefreshToken>> ActiveRefreshTokensAsync(Guid memberId, CancellationToken ct);

    Task AddRefreshTokenAsync(RefreshToken token, CancellationToken ct);
}
