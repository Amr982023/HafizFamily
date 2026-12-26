using Dafter.Domain.Market;
using Dafter.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Infrastructure.Market;

public sealed class MarketRepository(AppDbContext db) : GenericRepository<MarketItem>(db), IMarketRepository
{
    public async Task<IReadOnlyList<MarketRow>> ListAsync(MarketStatus? status, CancellationToken ct)
    {
        var query = db.MarketItems.AsQueryable();
        query = status is not null
            ? query.Where(m => m.Status == status)
            : query.Where(m => m.Status != MarketStatus.Closed);

        return await query.OrderByDescending(m => m.CreatedAt)
            .Select(m => new MarketRow(m.Id, m.Title, m.Description, m.Price, m.LendOnly, m.ImageId,
                db.Members.Where(x => x.Id == m.OwnerId).Select(x => x.FullName).FirstOrDefault() ?? "",
                m.OwnerId, m.Status, m.CreatedAt))
            .ToListAsync(ct);
    }

    public Task<MarketItem?> FindItemAsync(Guid itemId, CancellationToken ct) =>
        db.MarketItems.FirstOrDefaultAsync(m => m.Id == itemId, ct);
}
