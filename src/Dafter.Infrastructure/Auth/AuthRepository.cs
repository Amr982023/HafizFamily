using Dafter.Domain.Auth;
using Dafter.Domain.Members;
using Dafter.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Infrastructure.Auth;

public sealed class AuthRepository(AppDbContext db) : IAuthRepository
{
    public Task<Member?> FindMemberByEmailAsync(string email, CancellationToken ct) =>
        db.Members.FirstOrDefaultAsync(m => m.Email == email, ct);

    public Task<bool> EmailExistsAsync(string email, CancellationToken ct) =>
        db.Members.AnyAsync(m => m.Email == email, ct);

    public Task<Member?> ReadProfileAsync(Guid memberId, CancellationToken ct) =>
        db.Members.AsNoTracking().FirstOrDefaultAsync(m => m.Id == memberId, ct);

    public async Task AddMemberAsync(Member member, CancellationToken ct) => await db.Members.AddAsync(member, ct);

    public async Task AddOtpAsync(OtpCode code, CancellationToken ct) => await db.OtpCodes.AddAsync(code, ct);

    public Task<OtpCode?> FindOtpAsync(string email, OtpPurpose purpose, string bindingId, CancellationToken ct) =>
        db.OtpCodes
            .Where(o => o.Email == email && o.Purpose == purpose && o.BindingId == bindingId && o.ConsumedAt == null)
            .OrderByDescending(o => o.CreatedAt)
            .FirstOrDefaultAsync(ct);

    public Task<RefreshToken?> FindRefreshTokenAsync(string tokenHash, CancellationToken ct) =>
        db.RefreshTokens.FirstOrDefaultAsync(r => r.TokenHash == tokenHash, ct);

    public async Task<IReadOnlyList<RefreshToken>> ActiveRefreshTokensAsync(Guid memberId, CancellationToken ct) =>
        await db.RefreshTokens.Where(r => r.MemberId == memberId && r.RevokedAt == null).ToListAsync(ct);

    public async Task AddRefreshTokenAsync(RefreshToken token, CancellationToken ct) =>
        await db.RefreshTokens.AddAsync(token, ct);
}
