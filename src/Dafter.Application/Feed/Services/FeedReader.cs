using Dafter.Application.Common;
using Dafter.Application.Feed.Interfaces;
using Dafter.Domain.Common;

namespace Dafter.Application.Feed;

public sealed class FeedReader(IUnitOfWork unitOfWork) : IFeedReader
{
    public async Task<IReadOnlyList<PostDto>> ListAsync(Guid viewerId, int take, DateTimeOffset? before,
        SectionFilter? filter, CancellationToken ct)
    {
        take = Math.Clamp(take, 1, 50);

        // Filtered and paged in the database, not on a list already in memory.
        var rows = await unitOfWork.Posts.ListPostsAsync(viewerId, take, before,
            filter?.MemberId, filter?.Year, filter?.Month, filter?.Day, ct);

        return rows.Select(p => new PostDto(p.Id, p.AuthorId, p.AuthorName, p.Body, p.CreatedAt,
            p.ImageIds, p.Reactions, p.Comments, p.AuthorId == viewerId, p.LikedByMe)).ToList();
    }
}
