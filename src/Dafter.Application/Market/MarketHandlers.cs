using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Market;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Market;

public sealed record MarketItemDto(Guid Id, string Title, string? Description, decimal? Price, bool LendOnly,
    Guid? ImageId, string OwnerName, Guid OwnerId, string Status, DateTimeOffset CreatedAt, bool Mine);

public sealed class MarketReader(IAppDbContext db)
{
    public async Task<IReadOnlyList<MarketItemDto>> ListAsync(Guid viewerId, string? status, CancellationToken ct)
    {
        var query = db.MarketItems.AsQueryable();
        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<MarketStatus>(status, true, out var parsed))
            query = query.Where(m => m.Status == parsed);
        else
            query = query.Where(m => m.Status != MarketStatus.Closed);

        return await query.OrderByDescending(m => m.CreatedAt)
            .Select(m => new MarketItemDto(m.Id, m.Title, m.Description, m.Price, m.LendOnly, m.ImageId,
                db.Members.Where(x => x.Id == m.OwnerId).Select(x => x.FullName).FirstOrDefault() ?? "",
                m.OwnerId, m.Status.ToString(), m.CreatedAt, m.OwnerId == viewerId))
            .ToListAsync(ct);
    }
}

public sealed class MarketWriteHandler(IAppDbContext db, IClock clock)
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
