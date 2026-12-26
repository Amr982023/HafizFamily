using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Kitchen;
using Microsoft.EntityFrameworkCore;

using Dafter.Application.Kitchen.Interfaces;

namespace Dafter.Application.Kitchen;

public sealed class KitchenArchive(IAppDbContext db) : IKitchenArchive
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
