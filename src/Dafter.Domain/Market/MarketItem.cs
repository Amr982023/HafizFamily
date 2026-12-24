namespace Dafter.Domain.Market;

public enum MarketStatus { Open = 0, Reserved = 1, Closed = 2 }

public sealed class MarketItem
{
    private MarketItem() { }

    public MarketItem(Guid id, string title, string? description, decimal? price, bool lendOnly, Guid? imageId, Guid ownerId, DateTimeOffset createdAt)
    {
        if (string.IsNullOrWhiteSpace(title)) throw new DomainException("market.title_required", "An item needs a title.");
        Id = id;
        Title = title.Trim();
        Description = description;
        Price = price;
        LendOnly = lendOnly;
        ImageId = imageId;
        OwnerId = ownerId;
        CreatedAt = createdAt;
        Status = MarketStatus.Open;
    }

    public Guid Id { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public decimal? Price { get; private set; }
    public bool LendOnly { get; private set; }
    public Guid? ImageId { get; private set; }
    public Guid OwnerId { get; private set; }
    public MarketStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public void SetStatus(MarketStatus status) => Status = status;
}
