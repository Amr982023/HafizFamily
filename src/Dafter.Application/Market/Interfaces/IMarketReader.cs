using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Market;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Market.Interfaces;

public interface IMarketReader
{
    Task<IReadOnlyList<MarketItemDto>> ListAsync(Guid viewerId, string? status, CancellationToken ct);
}
