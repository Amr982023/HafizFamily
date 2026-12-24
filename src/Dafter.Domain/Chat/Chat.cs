namespace Dafter.Domain.Chat;

public sealed class Message
{
    public static readonly TimeSpan SelfDeleteWindow = TimeSpan.FromMinutes(5);

    private Message() { }

    public Message(Guid id, Guid authorId, string body, Guid? replyToId, DateTimeOffset createdAt)
    {
        if (string.IsNullOrWhiteSpace(body)) throw new DomainException("message.empty", "A message needs words.");
        Id = id;
        AuthorId = authorId;
        Body = body.Trim();
        ReplyToId = replyToId;
        CreatedAt = createdAt;
    }

    public Guid Id { get; private set; }
    public Guid AuthorId { get; private set; }
    public string Body { get; private set; } = string.Empty;
    public Guid? ReplyToId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? DeletedAt { get; private set; }
    public Guid? DeletedBy { get; private set; }
    public bool DeletedByAdmin { get; private set; }

    public bool CanBeDeletedBy(Guid memberId, bool isAdmin, DateTimeOffset now)
    {
        if (DeletedAt is not null) return false;
        if (isAdmin) return true;
        return AuthorId == memberId && now - CreatedAt <= SelfDeleteWindow;
    }

    /// <summary>The window is checked against the server clock, never a client-supplied timestamp.</summary>
    public void Delete(Guid actorId, bool byAdmin, DateTimeOffset now)
    {
        if (DeletedAt is not null) throw new DomainException("message.already_deleted", "This message is already deleted.");
        if (!byAdmin && now - CreatedAt > SelfDeleteWindow)
            throw new DomainException("message.window_closed", "The five minutes are over.");
        DeletedAt = now;
        DeletedBy = actorId;
        DeletedByAdmin = byAdmin;
    }
}

public sealed class MessageReaction
{
    public Guid Id { get; set; }
    public Guid MessageId { get; set; }
    public Guid MemberId { get; set; }
    public string Emoji { get; set; } = "👍";
    public DateTimeOffset CreatedAt { get; set; }
}

/// <summary>Append-only. Nothing is deleted from it, so an admin delete always leaves a trace.</summary>
public sealed class ModerationLog
{
    public Guid Id { get; set; }
    public Guid ActorId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string TargetType { get; set; } = string.Empty;
    public Guid TargetId { get; set; }
    public string? Detail { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
