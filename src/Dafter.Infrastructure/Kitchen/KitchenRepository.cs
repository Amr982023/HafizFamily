using Dafter.Domain.Feed;
using Dafter.Domain.Kitchen;
using Dafter.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Infrastructure.Kitchen;

public sealed class KitchenRepository(AppDbContext db) : IKitchenRepository
{
    public async Task<IReadOnlyList<DishRow>> ListAsync(Guid viewerId, string? weekKey, KitchenFilter filter, CancellationToken ct)
    {
        var query = db.Dishes.Where(d => d.DeletedAt == null);

        // Default view stays the current week; any filter switches to a search across weeks.
        if (filter.IsEmpty)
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
            .Select(d => new DishRow(d.Id, d.Name, d.Note, d.OwnerId,
                db.Members.Where(m => m.Id == d.OwnerId).Select(m => m.FullName).FirstOrDefault() ?? "",
                d.ImageId,
                db.DishVotes.Count(v => v.DishId == d.Id),
                db.DishVotes.Any(v => v.DishId == d.Id && v.MemberId == viewerId),
                d.CreatedAt,
                db.Reactions.Count(r => r.Target == ReactionTarget.Dish && r.TargetId == d.Id),
                db.Reactions.Any(r => r.Target == ReactionTarget.Dish && r.TargetId == d.Id && r.MemberId == viewerId),
                db.Comments.Count(c => c.Target == EngagementTarget.Dish && c.TargetId == d.Id)))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<string>> RecentWeekKeysAsync(int weeks, CancellationToken ct) =>
        await db.Dishes.Where(d => d.DeletedAt == null)
            .Select(d => d.WeekKey).Distinct().OrderByDescending(w => w)
            .Take(Math.Clamp(weeks, 1, 12)).ToListAsync(ct);

    public Task<Dish?> FindDishAsync(Guid dishId, CancellationToken ct) =>
        db.Dishes.FirstOrDefaultAsync(d => d.Id == dishId && d.DeletedAt == null, ct);

    public async Task AddDishAsync(Dish dish, CancellationToken ct) => await db.Dishes.AddAsync(dish, ct);

    public Task<DishVote?> FindVoteAsync(Guid dishId, Guid memberId, CancellationToken ct) =>
        db.DishVotes.FirstOrDefaultAsync(v => v.DishId == dishId && v.MemberId == memberId, ct);

    public async Task AddVoteAsync(DishVote vote, CancellationToken ct) => await db.DishVotes.AddAsync(vote, ct);

    public void RemoveVote(DishVote vote) => db.DishVotes.Remove(vote);

    public Task<int> CountVotesAsync(Guid dishId, CancellationToken ct) =>
        db.DishVotes.CountAsync(v => v.DishId == dishId, ct);
}
