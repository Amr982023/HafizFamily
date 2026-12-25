namespace Dafter.Domain.Notifications;

public enum NotificationKind
{
    ChatReply = 0,
    EventNew = 1,
    RsvpChange = 2,
    MemoryNew = 3,
    DishNew = 4,
    MemberPending = 5
}

/// <summary>
/// One row per member per event worth telling them about. Only important things reach
/// here: a reply to something they wrote, a new event, an RSVP answer on an event they
/// created, a new memory, a new dish in the week's vote, and an account waiting for the
/// admin. Unread is decided by the member's own last-seen marker, not a fake flag.
/// </summary>
public sealed class Notification
{
    private Notification() { }

    private Notification(Guid id, Guid memberId, NotificationKind kind, string section, string title,
        string? body, Guid? targetId, DateTimeOffset createdAt)
    {
        Id = id;
        MemberId = memberId;
        Kind = kind;
        Section = section;
        Title = title;
        Body = body;
        TargetId = targetId;
        CreatedAt = createdAt;
    }

    public Guid Id { get; private set; }
    public Guid MemberId { get; private set; }
    public NotificationKind Kind { get; private set; }
    public string Section { get; private set; } = string.Empty;
    public string Title { get; private set; } = string.Empty;
    public string? Body { get; private set; }
    public Guid? TargetId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public static Notification Create(Guid memberId, NotificationKind kind, string section, string title,
        string? body, Guid? targetId, DateTimeOffset now) =>
        new(Guid.NewGuid(), memberId, kind, section, title, body, targetId, now);
}
