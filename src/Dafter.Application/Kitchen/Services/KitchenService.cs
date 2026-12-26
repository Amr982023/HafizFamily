using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Application.Kitchen.Interfaces;
using Dafter.Domain.Common;
using Dafter.Domain.Kitchen;
using Dafter.Domain.Notifications;

namespace Dafter.Application.Kitchen;

public sealed class KitchenService(IUnitOfWork unitOfWork, IClock clock) : IKitchenService
{
    public static string WeekKeyFor(DateTimeOffset now) =>
        $"{System.Globalization.ISOWeek.GetYear(now.UtcDateTime)}-W{System.Globalization.ISOWeek.GetWeekOfYear(now.UtcDateTime):D2}";

    public async Task<IReadOnlyList<DishDto>> ListAsync(Guid viewerId, string? weekKey, SectionFilter? filter, CancellationToken ct)
    {
        var search = filter is null || filter.IsEmpty
            ? KitchenFilter.None
            : new KitchenFilter(filter.MemberId, filter.Year, filter.Month, filter.Day);

        var rows = await unitOfWork.Kitchen.ListAsync(viewerId, weekKey, search, ct);
        return rows.Select(ToDto).ToList();
    }

    public async Task<DishDto?> WinnerAsync(string weekKey, CancellationToken ct)
    {
        var all = await ListAsync(Guid.Empty, weekKey, SectionFilter.None, ct);
        return all.OrderByDescending(d => d.Votes).FirstOrDefault();
    }

    /// <summary>The last weeks, with the dish that won each one.</summary>
    public async Task<IReadOnlyList<WeekWinner>> ArchiveAsync(int weeks, CancellationToken ct)
    {
        var weekKeys = await unitOfWork.Kitchen.RecentWeekKeysAsync(weeks, ct);
        var winners = new List<WeekWinner>();

        foreach (var weekKey in weekKeys)
        {
            var dishes = await unitOfWork.Kitchen.ListAsync(Guid.Empty, weekKey, KitchenFilter.None, ct);
            if (dishes.Count == 0) continue;
            var top = dishes.OrderByDescending(d => d.Votes).First();
            winners.Add(new WeekWinner(weekKey, top.Name, top.OwnerName, top.ImageId, top.Votes, dishes.Count));
        }

        return winners;
    }

    public async Task<Result<Guid>> AddDishAsync(Guid ownerId, string name, Guid imageId, string? note, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(name)) return Result<Guid>.Fail("dish.name_required", "اسم الطبق مطلوب.");
        if (imageId == Guid.Empty) return Result<Guid>.Fail("dish.image_required", "لازم صورة للطبق.");

        var now = clock.UtcNow;
        var dish = new Dish(Guid.NewGuid(), name, ownerId, imageId, WeekKeyFor(now), now);
        dish.Describe(note);
        await unitOfWork.Kitchen.AddDishAsync(dish, ct);
        await unitOfWork.SaveChangesAsync(ct);

        await Notifications.Notifier.FanOutAsync(unitOfWork, clock,
            NotificationKind.DishNew, "kitchen",
            $"طبق جديد في تصويت الأسبوع: {dish.Name}", null, dish.Id, ownerId, ct);

        return Result<Guid>.Ok(dish.Id);
    }

    public async Task<Result<int>> VoteAsync(Guid memberId, Guid dishId, CancellationToken ct)
    {
        var dish = await unitOfWork.Kitchen.FindDishAsync(dishId, ct);
        if (dish is null) return Result<int>.Fail("dish.not_found", "الطبق مش موجود.");

        var existing = await unitOfWork.Kitchen.FindVoteAsync(dishId, memberId, ct);
        if (existing is not null)
        {
            unitOfWork.Kitchen.RemoveVote(existing);
            await unitOfWork.SaveChangesAsync(ct);
            return Result<int>.Ok(await unitOfWork.Kitchen.CountVotesAsync(dishId, ct));
        }

        await unitOfWork.Kitchen.AddVoteAsync(new DishVote
        {
            Id = Guid.NewGuid(), DishId = dishId, MemberId = memberId, CreatedAt = clock.UtcNow
        }, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return Result<int>.Ok(await unitOfWork.Kitchen.CountVotesAsync(dishId, ct));
    }

    private static DishDto ToDto(DishRow d) =>
        new(d.Id, d.Name, d.Note, d.OwnerId, d.OwnerName, d.ImageId,
            d.Votes, d.VotedByMe, d.CreatedAt, d.Likes, d.LikedByMe, d.Comments);
}
