using Dafter.Application.Common;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Sections;

/// <summary>The years a section really holds, newest first.</summary>
public sealed record SectionYearsDto(IReadOnlyList<int> Years);

/// <summary>
/// One answer for the filter row every section shares: which years are worth offering.
/// The years come from what is actually stored, so a year with nothing in it is never
/// shown, and a memory written for an old year shows up as soon as it is saved.
/// </summary>
public sealed class SectionYearsReader(IAppDbContext db)
{
    public async Task<SectionYearsDto> HandleAsync(string? section, CancellationToken ct)
    {
        IQueryable<int> years = section?.Trim().ToLowerInvariant() switch
        {
            "memories" => db.Memories.Where(m => m.DeletedAt == null).Select(m => m.Year),
            "feed" => db.Posts.Where(p => p.DeletedAt == null).Select(p => p.CreatedAt.Year),
            "kitchen" => db.Dishes.Where(d => d.DeletedAt == null).Select(d => d.CreatedAt.Year),
            "calendar" => db.Events.Where(e => e.CancelledAt == null).Select(e => e.StartsAt.Year),
            _ => Array.Empty<int>().AsQueryable()
        };

        var list = await years.Distinct().OrderByDescending(y => y).Take(60).ToListAsync(ct);
        return new SectionYearsDto(list);
    }
}
