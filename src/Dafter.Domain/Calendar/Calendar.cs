namespace Dafter.Domain.Calendar;

public enum EventKind { Gathering = 0, Wedding = 1, Condolence = 2, Other = 3 }

public sealed class Event
{
    private Event() { }

    public Event(Guid id, string title, DateTimeOffset startsAt, string? place, EventKind kind, Guid createdById, DateTimeOffset createdAt)
    {
        if (string.IsNullOrWhiteSpace(title)) throw new DomainException("event.title_required", "An event needs a title.");
        Id = id;
        Title = title.Trim();
        StartsAt = startsAt;
        Place = place;
        Kind = kind;
        CreatedById = createdById;
        CreatedAt = createdAt;
    }

    public Guid Id { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public DateTimeOffset StartsAt { get; private set; }
    public string? Place { get; private set; }
    public EventKind Kind { get; private set; }
    public Guid CreatedById { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? CancelledAt { get; private set; }

    public void Cancel(DateTimeOffset now) => CancelledAt ??= now;
}

public enum RsvpAnswer { Yes = 0, No = 1, Maybe = 2 }

public sealed class Rsvp
{
    public Guid Id { get; set; }
    public Guid EventId { get; set; }
    public Guid MemberId { get; set; }
    public RsvpAnswer Answer { get; set; }
    public int Headcount { get; set; } = 1;
    public DateTimeOffset UpdatedAt { get; set; }
}
