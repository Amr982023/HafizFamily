using Dafter.Application.Common;
using Dafter.Domain.Feed;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Feed.Interfaces;

public interface IReactHandler
{
    Task<Result<bool>> HandleAsync(Guid memberId, ReactionTarget target, Guid targetId, string kind, CancellationToken ct);
}
