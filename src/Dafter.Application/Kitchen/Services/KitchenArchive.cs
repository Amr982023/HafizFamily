using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Application.Kitchen.Interfaces;
using Dafter.Domain.Common;
using Dafter.Domain.Kitchen;

namespace Dafter.Application.Kitchen;

public sealed class KitchenArchive(IUnitOfWork unitOfWork) : IKitchenArchive
{
    /// <summary>The last weeks, with the dish that won each one.</summary>
    public async Task<IReadOnlyList<WeekWinner>> WinnersAsync(int weeks, CancellationToken ct)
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
}
