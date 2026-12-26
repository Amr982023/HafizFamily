using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Kitchen;
using Microsoft.EntityFrameworkCore;

using Dafter.Application.Kitchen.Interfaces;

namespace Dafter.Application.Kitchen;

public sealed class AddDishHandler(IAppDbContext db, IClock clock) : IAddDishHandler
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
