namespace Dafter.Domain.Feed;

/// <summary>One comment as a post shows it, with the name of whoever wrote it.</summary>
public sealed record CommentRow(Guid Id, string AuthorName, Guid AuthorId, string Body, DateTimeOffset CreatedAt);

/// <summary>One member who reacted to something.</summary>
public sealed record ReactorRow(Guid MemberId, string FullName);

public interface IEngagementRepository
{
    Task<IReadOnlyList<CommentRow>> CommentsAsync(EngagementTarget target, Guid targetId, CancellationToken ct);

    Task AddCommentAsync(Comment comment, CancellationToken ct);

    Task<Reaction?> FindReactionAsync(ReactionTarget target, Guid targetId, Guid memberId, CancellationToken ct);

    Task AddReactionAsync(Reaction reaction, CancellationToken ct);

    void RemoveReaction(Reaction reaction);

    Task<IReadOnlyList<ReactorRow>> ReactorsAsync(ReactionTarget target, Guid targetId, CancellationToken ct);
}
