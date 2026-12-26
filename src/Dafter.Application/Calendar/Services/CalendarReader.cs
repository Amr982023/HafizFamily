using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Application.Calendar.Interfaces;
using Dafter.Domain.Calendar;
using Dafter.Domain.Common;

namespace Dafter.Application.Calendar;

public sealed class CalendarReader(IUnitOfWork unitOfWork, IClock clock) : ICalendarReader
{
    public async Task<IReadOnlyList<EventDto>> MonthAsync(Guid viewerId, int year, int month, int? day, Guid? memberId, CancellationToken ct)
    {
        var from = new DateTimeOffset(new DateTime(year, month, 1, 0, 0, 0, DateTimeKind.Utc));
        var to = from.AddMonths(1);

        if (day is not null && day >= 1 && day <= DateTime.DaysInMonth(year, month))
        {
            from = new DateTimeOffset(new DateTime(year, month, day.Value, 0, 0, 0, DateTimeKind.Utc));
            to = from.AddDays(1);
        }

        var rows = await unitOfWork.Calendar.MonthAsync(from, to, memberId, viewerId, ct);
        return rows.Select(ToDto).ToList();
    }

    /// <summary>Birthdays come from member profiles, so nobody enters them twice.</summary>
    public async Task<IReadOnlyList<BirthdayDto>> BirthdaysAsync(int withinDays, CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(clock.UtcNow.UtcDateTime);
        var members = await unitOfWork.Calendar.BirthdaysAsync(ct);

        return members
            .Select(m =>
            {
                var birth = m.BirthDate;
                var next = new DateOnly(today.Year, birth.Month, birth.Day);
                if (next < today) next = new DateOnly(today.Year + 1, birth.Month, birth.Day);
                return new { m.Id, m.FullName, Birth = birth, Next = next };
            })
            .Where(x => x.Next.DayNumber - today.DayNumber <= withinDays)
            .OrderBy(x => x.Next)
            .Select(x => new BirthdayDto(x.Id, x.FullName, x.Birth, x.Next.Year - x.Birth.Year))
            .ToList();
    }

    public async Task<UpcomingDto> UpcomingAsync(Guid viewerId, CancellationToken ct)
    {
        var events = await unitOfWork.Calendar.UpcomingAsync(clock.UtcNow, 10, ct);
        return new UpcomingDto(events.Select(ToDto).ToList(), await BirthdaysAsync(60, ct));
    }

    private static EventDto ToDto(EventRow e) =>
        new(e.Id, e.Title, e.StartsAt, e.Place, e.Kind.ToString(), e.CreatorName,
            e.Yes, e.No, e.Maybe, e.Headcount, e.ViewerAnswer, e.Cancelled);
}
