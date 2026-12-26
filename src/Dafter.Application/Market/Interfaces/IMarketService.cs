using Dafter.Application.Common;
using Dafter.Domain.Common;
using Dafter.Domain.Market;

namespace Dafter.Application.Market.Interfaces;

/// <summary>What the family lends and gives away: the list, posting an item, and changing its state.</summary>
public interface IMarketService
{
    Task<IReadOnlyList<MarketItemDto>> ListAsync(Guid viewerId, string? status, CancellationToken ct);

    Task<Result<Guid>> CreateAsync(Guid ownerId, string title, string? description, decimal? price, bool lendOnly, Guid? imageId, CancellationToken ct);

    Task<Result<bool>> SetStatusAsync(Guid actorId, bool isAdmin, Guid itemId, MarketStatus status, CancellationToken ct);
}
