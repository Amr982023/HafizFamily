using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Kitchen;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Kitchen;

public sealed record DishDto(Guid Id, string Name, string? Note, Guid OwnerId, string OwnerName, Guid ImageId,
    int Votes, bool VotedByMe, DateTimeOffset CreatedAt);

public sealed class KitchenReader(IAppDbContext db)
{
    public async Task<IReadOnlyList<DishDto>> ListAsync(Guid viewerId, string weekKey, CancellationToken ct)
    {
        return await db.Dishes
            .Where(d => d.DeletedAt == null && d.WeekKey == weekKey)
            .OrderByDescending(d => db.DishVotes.Count(v => v.DishId == d.Id))
            .ThenByDescending(d => d.CreatedAt)
            .Select(d => new DishDto(d.Id, d.Name, d.Note, d.OwnerId,
                db.Members.Where(m => m.Id == d.OwnerId).Select(m => m.FullName).FirstOrDefault() ?? "",
                d.ImageId,
                db.DishVotes.Count(v => v.DishId == d.Id),
                db.DishVotes.Any(v => v.DishId == d.Id && v.MemberId == viewerId),
                d.CreatedAt))
            .ToListAsync(ct);
    }

    public async Task<DishDto?> WinnerAsync(string weekKey, CancellationToken ct)
    {
        var all = await ListAsync(Guid.Empty, weekKey, ct);
        return all.OrderByDescending(d => d.Votes).FirstOrDefault();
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
