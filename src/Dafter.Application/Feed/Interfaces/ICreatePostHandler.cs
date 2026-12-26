using Dafter.Application.Common;
using Dafter.Domain.Feed;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Feed.Interfaces;

public interface ICreatePostHandler
{
    Task<Result<Guid>> HandleAsync(Guid authorId, CreatePostRequest request, CancellationToken ct);
}
