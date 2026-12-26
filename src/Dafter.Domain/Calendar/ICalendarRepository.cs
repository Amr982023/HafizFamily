namespace Dafter.Domain.Calendar;

/// <summary>One event as the calendar lists it: the details plus the three counts the UI shows.</summary>
public sealed record EventRow(Guid Id, string Title, DateTimeOffset StartsAt, string? Place, EventKind Kind,
    string CreatorName, int Yes, int No, int Maybe, int Headcount, string? ViewerAnswer, bool Cancelled);

public sealed record MemberBirthdayRow(Guid Id, string FullName, DateOnly BirthDate);

public interface ICalendarRepository
{
    Task<IReadOnlyList<EventRow>> MonthAsync(DateTimeOffset from, DateTimeOffset to, Guid? memberId, Guid viewerId, CancellationToken ct);

    Task<IReadOnlyList<EventRow>> UpcomingAsync(DateTimeOffset now, int take, CancellationToken ct);

    Task<IReadOnlyList<MemberBirthdayRow>> BirthdaysAsync(CancellationToken ct);

    Task<Event?> FindEventAsync(Guid eventId, CancellationToken ct);

    Task<Rsvp?> FindRsvpAsync(Guid eventId, Guid memberId, CancellationToken ct);

    Task AddEventAsync(Event evt, CancellationToken ct);

    Task AddRsvpAsync(Rsvp rsvp, CancellationToken ct);
}
