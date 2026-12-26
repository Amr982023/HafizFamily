using Dafter.Application.Market.Interfaces;
using Dafter.Domain.Common;
using Dafter.Domain.Market;

namespace Dafter.Application.Market;

public sealed class MarketReader(IUnitOfWork unitOfWork) : IMarketReader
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
}
