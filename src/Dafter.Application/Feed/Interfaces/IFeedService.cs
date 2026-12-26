using Dafter.Application.Common;
using Dafter.Domain.Common;
using Dafter.Domain.Feed;

namespace Dafter.Application.Feed.Interfaces;

/// <summary>The notebook's wall: the posts, writing one, taking one back, and reacting to one.</summary>
public interface IFeedService
{
    Task<IReadOnlyList<PostDto>> ListAsync(Guid viewerId, int take, DateTimeOffset? before, SectionFilter? filter, CancellationToken ct);

    Task<Result<Guid>> CreatePostAsync(Guid authorId, CreatePostRequest request, CancellationToken ct);

    Task<Result<bool>> DeletePostAsync(Guid actorId, bool isAdmin, Guid postId, CancellationToken ct);

    Task<Result<bool>> ReactAsync(Guid memberId, ReactionTarget target, Guid targetId, string kind, CancellationToken ct);
}
