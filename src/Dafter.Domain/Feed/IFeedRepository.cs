namespace Dafter.Domain.Feed;

/// <summary>One post as the feed shows it: who wrote it, what it carries, and how it was received.</summary>
public sealed record FeedPostRow(Guid Id, Guid AuthorId, string AuthorName, string Body, DateTimeOffset CreatedAt,
    IReadOnlyList<Guid> ImageIds, int Reactions, int Comments, bool LikedByMe);

public interface IFeedRepository : Common.IRepository<Post>
{
    /// <summary>The page of posts, filtered and paged in the database, newest first.</summary>
    Task<IReadOnlyList<FeedPostRow>> ListPostsAsync(Guid viewerId, int take, DateTimeOffset? before,
        Guid? memberId, int? year, int? month, int? day, CancellationToken ct);

    Task<Post?> FindPostAsync(Guid postId, CancellationToken ct);

    void AddImage(PostImage image);
}
