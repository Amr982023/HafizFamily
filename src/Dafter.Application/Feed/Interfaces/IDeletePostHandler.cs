using Dafter.Application.Common;
using Dafter.Domain.Feed;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Feed.Interfaces;

public interface IDeletePostHandler
{
    Task<Result<bool>> HandleAsync(Guid actorId, bool isAdmin, Guid postId, CancellationToken ct);
}
