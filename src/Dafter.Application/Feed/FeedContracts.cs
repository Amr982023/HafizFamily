using Dafter.Application.Common;
using Dafter.Domain.Feed;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Feed;

public sealed record PostDto(Guid Id, Guid AuthorId, string AuthorName, string Body, DateTimeOffset CreatedAt,
    IReadOnlyList<Guid> ImageIds, int Reactions, int Comments, bool Mine, bool LikedByMe);

public sealed record CreatePostRequest(string Body, IReadOnlyList<Guid>? ImageIds);
