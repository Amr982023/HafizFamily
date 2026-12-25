using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Kitchen;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Kitchen;

public sealed record DishDto(Guid Id, string Name, string? Note, Guid OwnerId, string OwnerName, Guid ImageId,
    int Votes, bool VotedByMe, DateTimeOffset CreatedAt, int Likes, bool LikedByMe, int Comments);

public sealed class KitchenReader(IAppDbContext db)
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

public sealed record WeekWinner(string WeekKey, string Name, string OwnerName, Guid ImageId, int Votes, int Dishes);

public sealed class KitchenArchive(IAppDbContext db)
{
    /// <summary>The last weeks, with the dish that won each one.</summary>
    public async Task<IReadOnlyList<WeekWinner>> WinnersAsync(int weeks, CancellationToken ct)
    {
        var weekKeys = await db.Dishes.Where(d => d.DeletedAt == null)
            .Select(d => d.WeekKey).Distinct().OrderByDescending(w => w).Take(Math.Clamp(weeks, 1, 12)).ToListAsync(ct);

        var winners = new List<WeekWinner>();
        foreach (var weekKey in weekKeys)
        {
            var dishes = await db.Dishes.Where(d => d.DeletedAt == null && d.WeekKey == weekKey)
                .Select(d => new
                {
                    d.Name, d.OwnerId, d.ImageId,
                    Votes = db.DishVotes.Count(v => v.DishId == d.Id),
                    OwnerName = db.Members.Where(m => m.Id == d.OwnerId).Select(m => m.FullName).FirstOrDefault() ?? ""
                })
                .ToListAsync(ct);

            if (dishes.Count == 0) continue;
            var top = dishes.OrderByDescending(d => d.Votes).First();
            winners.Add(new WeekWinner(weekKey, top.Name, top.OwnerName, top.ImageId, top.Votes, dishes.Count));
        }

        return winners;
    }
}

public sealed class AddDishHandler(IAppDbContext db, IClock clock)
{
    public static string WeekKeyFor(DateTimeOffset now) =>
        $"{System.Globalization.ISOWeek.GetYear(now.UtcDateTime)}-W{System.Globalization.ISOWeek.GetWeekOfYear(now.UtcDateTime):D2}";

    public async Task<Result<Guid>> HandleAsync(Guid ownerId, string name, Guid imageId, string? note, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(name)) return Result<Guid>.Fail("dish.name_required", "اسم الطبق مطلوب.");
        if (imageId == Guid.Empty) return Result<Guid>.Fail("dish.image_required", "لازم صورة للطبق.");

        var now = clock.UtcNow;
        var dish = new Dish(Guid.NewGuid(), name, ownerId, imageId, WeekKeyFor(now), now);
        dish.Describe(note);
        db.Dishes.Add(dish);
        await db.SaveChangesAsync(ct);

        await Dafter.Application.Notifications.Notifier.FanOutAsync(db, clock,
            Dafter.Domain.Notifications.NotificationKind.DishNew, "kitchen",
            $"طبق جديد في تصويت الأسبوع: {dish.Name}", null, dish.Id, ownerId, ct);

        return Result<Guid>.Ok(dish.Id);
    }
}

public sealed class VoteDishHandler(IAppDbContext db, IClock clock)
{
    public async Task<Result<int>> HandleAsync(Guid memberId, Guid dishId, CancellationToken ct)
    {
        var dish = await db.Dishes.FirstOrDefaultAsync(d => d.Id == dishId && d.DeletedAt == null, ct);
        if (dish is null) return Result<int>.Fail("dish.not_found", "الطبق مش موجود.");

        var existing = await db.DishVotes.FirstOrDefaultAsync(v => v.DishId == dishId && v.MemberId == memberId, ct);
        if (existing is not null)
        {
            db.DishVotes.Remove(existing);
            await db.SaveChangesAsync(ct);
            return Result<int>.Ok(await db.DishVotes.CountAsync(v => v.DishId == dishId, ct));
        }

        db.DishVotes.Add(new DishVote { Id = Guid.NewGuid(), DishId = dishId, MemberId = memberId, CreatedAt = clock.UtcNow });
        await db.SaveChangesAsync(ct);
        return Result<int>.Ok(await db.DishVotes.CountAsync(v => v.DishId == dishId, ct));
    }
}
