using Dafter.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Infrastructure.Persistence;

public sealed class SectionYearsRepository(AppDbContext db) : ISectionYearsRepository
{
    public async Task<IReadOnlyList<int>> YearsAsync(string section, int take, CancellationToken ct)
    {
        IQueryable<int> years = section switch
        {
            "memories" => db.Memories.Where(m => m.DeletedAt == null).Select(m => m.Year),
            "feed" => db.Posts.Where(p => p.DeletedAt == null).Select(p => p.CreatedAt.Year),
            "kitchen" => db.Dishes.Where(d => d.DeletedAt == null).Select(d => d.CreatedAt.Year),
            "calendar" => db.Events.Where(e => e.CancelledAt == null).Select(e => e.StartsAt.Year),
            _ => Array.Empty<int>().AsQueryable()
        };

        return await years.Distinct().OrderByDescending(y => y).Take(take).ToListAsync(ct);
    }
}
