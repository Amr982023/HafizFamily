using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Market;
using Microsoft.EntityFrameworkCore;

using Dafter.Application.Market.Interfaces;

namespace Dafter.Application.Market;

public sealed class MarketWriteHandler(IAppDbContext db, IClock clock) : IMarketWriteHandler
{
    public async Task<Result<Guid>> CreateAsync(Guid ownerId, string title, string? description, decimal? price, bool lendOnly, Guid? imageId, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(title)) return Result<Guid>.Fail("market.title_required", "اسم الحاجة مطلوب.");
        var item = new MarketItem(Guid.NewGuid(), title, description, price, lendOnly, imageId, ownerId, clock.UtcNow);
        db.MarketItems.Add(item);
        await db.SaveChangesAsync(ct);
        return Result<Guid>.Ok(item.Id);
    }

    public async Task<Result<bool>> SetStatusAsync(Guid actorId, bool isAdmin, Guid itemId, MarketStatus status, CancellationToken ct)
    {
        var item = await db.MarketItems.FirstOrDefaultAsync(m => m.Id == itemId, ct);
        if (item is null) return Result<bool>.Fail("market.not_found", "الحاجة مش موجودة.");
        if (!isAdmin && item.OwnerId != actorId) return Result<bool>.Fail("market.forbidden", "ده مش إعلانك.");
        item.SetStatus(status);
        await db.SaveChangesAsync(ct);
        return Result<bool>.Ok(true);
    }
}
