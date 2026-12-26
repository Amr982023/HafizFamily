namespace Dafter.Domain.Market;

/// <summary>One item as the market lists it: what it is, who is offering it, and its state.</summary>
public sealed record MarketRow(Guid Id, string Title, string? Description, decimal? Price, bool LendOnly,
    Guid? ImageId, string OwnerName, Guid OwnerId, MarketStatus Status, DateTimeOffset CreatedAt);

public interface IMarketRepository : Common.IRepository<MarketItem>
{
    Task<IReadOnlyList<MarketRow>> ListAsync(MarketStatus? status, CancellationToken ct);

    Task<MarketItem?> FindItemAsync(Guid itemId, CancellationToken ct);
}
