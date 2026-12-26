using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Market;
using Microsoft.EntityFrameworkCore;

using Dafter.Application.Market.Interfaces;

namespace Dafter.Application.Market;

public sealed class MarketReader(IAppDbContext db) : IMarketReader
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
