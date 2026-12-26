using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Application.Market.Interfaces;
using Dafter.Domain.Common;
using Dafter.Domain.Market;

namespace Dafter.Application.Market;

public sealed class MarketWriteHandler(IUnitOfWork unitOfWork, IClock clock) : IMarketWriteHandler
{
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
