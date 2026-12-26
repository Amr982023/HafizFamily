using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Market;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Market.Interfaces;

public interface IMarketWriteHandler
{
    Task<Result<Guid>> CreateAsync(Guid ownerId, string title, string? description, decimal? price, bool lendOnly, Guid? imageId, CancellationToken ct);
    Task<Result<bool>> SetStatusAsync(Guid actorId, bool isAdmin, Guid itemId, MarketStatus status, CancellationToken ct);
}
