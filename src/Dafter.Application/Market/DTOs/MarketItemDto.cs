using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Market;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Market;

public sealed record MarketItemDto(Guid Id, string Title, string? Description, decimal? Price, bool LendOnly,
    Guid? ImageId, string OwnerName, Guid OwnerId, string Status, DateTimeOffset CreatedAt, bool Mine);
