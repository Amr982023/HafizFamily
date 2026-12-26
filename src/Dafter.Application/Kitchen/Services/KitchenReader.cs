using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Kitchen;
using Microsoft.EntityFrameworkCore;

using Dafter.Application.Kitchen.Interfaces;

namespace Dafter.Application.Kitchen;

public sealed class KitchenReader(IAppDbContext db) : IKitchenReader
{
    public async Task<IReadOnlyList<DishDto>> ListAsync(Guid viewerId, string? weekKey, Dafter.Application.Common.SectionFilter? filter, CancellationToken ct)
    {
        var query = db.Dishes.Where(d => d.DeletedAt == null);

        // Default view stays the current week; any filter switches to a search across weeks.
        if (filter is null || filter.IsEmpty)
        {
            if (weekKey is not null) query = query.Where(d => d.WeekKey == weekKey);
        }
        else
        {
            if (filter.MemberId is not null) query = query.Where(d => d.OwnerId == filter.MemberId.Value);
            if (filter.Year is not null) query = query.Where(d => d.CreatedAt.Year == filter.Year.Value);
            if (filter.Month is not null) query = query.Where(d => d.CreatedAt.Month == filter.Month.Value);
            if (filter.Day is not null) query = query.Where(d => d.CreatedAt.Day == filter.Day.Value);
        }

        return await query
            .OrderByDescending(d => db.DishVotes.Count(v => v.DishId == d.Id))
            .ThenByDescending(d => d.CreatedAt)
            .Select(d => new DishDto(d.Id, d.Name, d.Note, d.OwnerId,
                db.Members.Where(m => m.Id == d.OwnerId).Select(m => m.FullName).FirstOrDefault() ?? "",
                d.ImageId,
                db.DishVotes.Count(v => v.DishId == d.Id),
                db.DishVotes.Any(v => v.DishId == d.Id && v.MemberId == viewerId),
                d.CreatedAt,
                db.Reactions.Count(r => r.Target == Dafter.Domain.Feed.ReactionTarget.Dish && r.TargetId == d.Id),
                db.Reactions.Any(r => r.Target == Dafter.Domain.Feed.ReactionTarget.Dish && r.TargetId == d.Id && r.MemberId == viewerId),
                db.Comments.Count(c => c.Target == Dafter.Domain.Feed.EngagementTarget.Dish && c.TargetId == d.Id)))
            .ToListAsync(ct);
    }

    public async Task<DishDto?> WinnerAsync(string weekKey, CancellationToken ct)
    {
        var all = await ListAsync(Guid.Empty, weekKey, Dafter.Application.Common.SectionFilter.None, ct);
        return all.OrderByDescending(d => d.Votes).FirstOrDefault();
    }
}
