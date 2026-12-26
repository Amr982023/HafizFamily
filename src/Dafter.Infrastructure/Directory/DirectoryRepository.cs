using Dafter.Domain.Directory;
using Dafter.Domain.Members;
using Dafter.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Infrastructure.Directory;

public sealed class DirectoryRepository(AppDbContext db) : GenericRepository<TrustEntry>(db), IDirectoryRepository
{
    public async Task<IReadOnlyList<TrustRow>> TrustAsync(TrustCategory? category, CancellationToken ct)
    {
        var query = db.TrustEntries.AsQueryable();
        if (category is not null) query = query.Where(t => t.Category == category);

        return await query.OrderByDescending(t => t.CreatedAt)
            .Select(t => new TrustRow(t.Id, t.Category, t.Name, t.Area, t.Phone, t.Note,
                db.Members.Where(m => m.Id == t.UsedByMemberId).Select(m => m.FullName).FirstOrDefault() ?? "",
                t.CreatedAt))
            .ToListAsync(ct);
    }

    /// <summary>
    /// Opt-in only: a member's number appears because they chose to show it. Their own row is always
    /// there, so they can see the number they saved and whether it is showing.
    /// </summary>
    public async Task<IReadOnlyList<NumberRow>> NumbersAsync(Guid viewerId, bool isAdmin, Guid? memberId, CancellationToken ct) =>
        await db.Members.Where(m => m.Status == MemberStatus.Active
                                    && (isAdmin || m.NumbersOptIn || m.Id == viewerId)
                                    && (memberId == null || m.Id == memberId))
            .OrderBy(m => m.FullName)
            .Select(m => new NumberRow(m.Id, m.FullName, m.NumbersOptIn ? m.Phone : null, m.Branch, m.NumbersOptIn))
            .ToListAsync(ct);

    /// <summary>Coarse by design: a city, never an address.</summary>
    public async Task<IReadOnlyList<MapPinRow>> MapAsync(CancellationToken ct) =>
        await db.Members.Where(m => m.Status == MemberStatus.Active && m.MapOptIn && m.City != null)
            .OrderBy(m => m.City)
            .Select(m => new MapPinRow(m.Id, m.FullName, m.City!, m.Branch))
            .ToListAsync(ct);
}
