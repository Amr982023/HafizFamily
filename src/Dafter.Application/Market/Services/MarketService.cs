using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Application.Market.Interfaces;
using Dafter.Domain.Common;
using Dafter.Domain.Market;

namespace Dafter.Application.Market;

public sealed class MarketService(IUnitOfWork unitOfWork, IClock clock) : IMarketService
{
    public async Task<IReadOnlyList<MarketItemDto>> ListAsync(Guid viewerId, string? status, CancellationToken ct)
    {
        MarketStatus? parsed = null;
        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<MarketStatus>(status, true, out var wanted))
            parsed = wanted;

        var rows = await unitOfWork.Market.ListAsync(parsed, ct);
        return rows.Select(m => new MarketItemDto(m.Id, m.Title, m.Description, m.Price, m.LendOnly, m.ImageId,
            m.OwnerName, m.OwnerId, m.Status.ToString(), m.CreatedAt, m.OwnerId == viewerId)).ToList();
    }

    public async Task<Result<Guid>> CreateAsync(Guid ownerId, string title, string? description, decimal? price, bool lendOnly, Guid? imageId, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(title)) return Result<Guid>.Fail("market.title_required", "اسم الحاجة مطلوب.");
        var item = new MarketItem(Guid.NewGuid(), title, description, price, lendOnly, imageId, ownerId, clock.UtcNow);
        await unitOfWork.Market.AddAsync(item, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return Result<Guid>.Ok(item.Id);
    }

    public async Task<Result<bool>> SetStatusAsync(Guid actorId, bool isAdmin, Guid itemId, MarketStatus status, CancellationToken ct)
    {
        var item = await unitOfWork.Market.FindItemAsync(itemId, ct);
        if (item is null) return Result<bool>.Fail("market.not_found", "الحاجة مش موجودة.");
        if (!isAdmin && item.OwnerId != actorId) return Result<bool>.Fail("market.forbidden", "ده مش إعلانك.");
        item.SetStatus(status);
        unitOfWork.Market.Update(item);
        await unitOfWork.SaveChangesAsync(ct);
        return Result<bool>.Ok(true);
    }
}
