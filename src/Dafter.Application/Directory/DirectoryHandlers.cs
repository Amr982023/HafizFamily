using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Directory;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Directory;

public sealed record TrustEntryDto(Guid Id, string Category, string Name, string? Area, string? Phone,
    string? Note, string UsedByName, DateTimeOffset CreatedAt);

public sealed record NumberDto(Guid MemberId, string Name, string? Phone, string? Branch, bool OptedIn);

public sealed record MapPinDto(Guid MemberId, string Name, string City, string? Branch);

public sealed class DirectoryReader(IAppDbContext db)
{
    public async Task<IReadOnlyList<TrustEntryDto>> TrustAsync(string? category, CancellationToken ct)
    {
        var query = db.TrustEntries.AsQueryable();
        if (!string.IsNullOrWhiteSpace(category) && Enum.TryParse<TrustCategory>(category, true, out var parsed))
            query = query.Where(t => t.Category == parsed);

        return await query.OrderByDescending(t => t.CreatedAt)
            .Select(t => new TrustEntryDto(t.Id, t.Category.ToString(), t.Name, t.Area, t.Phone, t.Note,
                db.Members.Where(m => m.Id == t.UsedByMemberId).Select(m => m.FullName).FirstOrDefault() ?? "",
                t.CreatedAt))
            .ToListAsync(ct);
    }

    /// <summary>Opt-in only: a member's number appears because they chose to show it.</summary>
    public async Task<IReadOnlyList<NumberDto>> NumbersAsync(bool isAdmin, Guid? memberId, CancellationToken ct) =>
        await db.Members.Where(m => m.Status == Domain.Members.MemberStatus.Active && (isAdmin || m.NumbersOptIn)
                                    && (memberId == null || m.Id == memberId))
            .OrderBy(m => m.FullName)
            .Select(m => new NumberDto(m.Id, m.FullName, m.NumbersOptIn ? m.Phone : null, m.Branch, m.NumbersOptIn))
            .ToListAsync(ct);

    /// <summary>Coarse by design: a city, never an address.</summary>
    public async Task<IReadOnlyList<MapPinDto>> MapAsync(CancellationToken ct) =>
        await db.Members.Where(m => m.Status == Domain.Members.MemberStatus.Active && m.MapOptIn && m.City != null)
            .OrderBy(m => m.City)
            .Select(m => new MapPinDto(m.Id, m.FullName, m.City!, m.Branch))
            .ToListAsync(ct);
}

public sealed class TrustWriteHandler(IAppDbContext db, IClock clock)
{
    public async Task<Result<Guid>> CreateAsync(Guid memberId, TrustCategory category, string name, string? area, string? phone, string? note, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(name)) return Result<Guid>.Fail("trust.name_required", "الاسم مطلوب.");
        var entry = new TrustEntry(Guid.NewGuid(), category, name, area, note, memberId, clock.UtcNow);
        entry.GetType();
        db.TrustEntries.Add(entry);
        await db.SaveChangesAsync(ct);
        return Result<Guid>.Ok(entry.Id);
    }
}
