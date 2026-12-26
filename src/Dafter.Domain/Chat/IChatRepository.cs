namespace Dafter.Domain.Chat;

/// <summary>One message as the chat lists it: the words, who wrote them, and what hangs off them.</summary>
public sealed record MessageRow(Guid Id, Guid AuthorId, string AuthorName, string Body, DateTimeOffset CreatedAt,
    Guid? ReplyToId, string? ReplyPreview, IReadOnlyList<string> Reactions, DateTimeOffset? DeletedAt, bool DeletedByAdmin);

/// <summary>One line of the moderation trail, as the admin log shows it.</summary>
public sealed record ModerationRow(Guid Id, string Action, string TargetType, Guid TargetId, string? Detail, DateTimeOffset CreatedAt);

public interface IChatRepository : Common.IRepository<Message>
{
    Task<IReadOnlyList<MessageRow>> ListAsync(DateTimeOffset? before, int take, CancellationToken ct);

    Task<Message?> FindMessageAsync(Guid messageId, CancellationToken ct);

    Task<Guid?> AuthorOfAsync(Guid messageId, CancellationToken ct);

    Task<MessageReaction?> FindReactionAsync(Guid messageId, Guid memberId, string emoji, CancellationToken ct);

    Task AddReactionAsync(MessageReaction reaction, CancellationToken ct);

    void RemoveReaction(MessageReaction reaction);

    Task AddLogAsync(ModerationLog log, CancellationToken ct);

    Task<IReadOnlyList<ModerationRow>> LogAsync(int take, CancellationToken ct);
}
