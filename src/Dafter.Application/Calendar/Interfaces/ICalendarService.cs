using Dafter.Application.Common;
using Dafter.Domain.Calendar;
using Dafter.Domain.Common;

namespace Dafter.Application.Calendar.Interfaces;

/// <summary>The family's calendar: the month, the upcoming list, the birthdays, and the answers on each event.</summary>
public interface ICalendarService
{
    Task<IReadOnlyList<EventDto>> MonthAsync(Guid viewerId, int year, int month, int? day, Guid? memberId, CancellationToken ct);

    Task<IReadOnlyList<BirthdayDto>> BirthdaysAsync(int withinDays, CancellationToken ct);

    Task<UpcomingDto> UpcomingAsync(Guid viewerId, CancellationToken ct);

    Task<Result<Guid>> CreateEventAsync(Guid authorId, string title, DateTimeOffset startsAt, string? place, EventKind kind, CancellationToken ct);

    Task<Result<bool>> RsvpAsync(Guid memberId, Guid eventId, RsvpAnswer answer, int headcount, CancellationToken ct);

    Task<Result<bool>> CancelEventAsync(Guid actorId, bool isAdmin, Guid eventId, CancellationToken ct);
}
