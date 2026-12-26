using Dafter.Application.Abstractions;
using Dafter.Application.Calendar.Interfaces;
using Dafter.Application.Common;
using Dafter.Domain.Calendar;
using Dafter.Domain.Common;
using Dafter.Domain.Notifications;

namespace Dafter.Application.Calendar;

public sealed class CalendarService(IUnitOfWork unitOfWork, IClock clock) : ICalendarService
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

    public async Task<Result<Guid>> CreateEventAsync(Guid authorId, string title, DateTimeOffset startsAt, string? place, EventKind kind, CancellationToken ct)
    {
        if (startsAt < clock.UtcNow.AddDays(-1)) return Result<Guid>.Fail("event.past", "التاريخ ده فات.");
        var evt = new Event(Guid.NewGuid(), title, startsAt, place, kind, authorId, clock.UtcNow);
        await unitOfWork.Calendar.AddEventAsync(evt, ct);
        await unitOfWork.SaveChangesAsync(ct);

        await Notifications.Notifier.FanOutAsync(unitOfWork, clock,
            NotificationKind.EventNew, "calendar",
            $"مناسبة جديدة: {evt.Title}",
            $"{evt.StartsAt:yyyy-MM-dd HH:mm}{(string.IsNullOrWhiteSpace(evt.Place) ? "" : " · " + evt.Place)}",
            evt.Id, authorId, ct);

        return Result<Guid>.Ok(evt.Id);
    }

    public async Task<Result<bool>> RsvpAsync(Guid memberId, Guid eventId, RsvpAnswer answer, int headcount, CancellationToken ct)
    {
        var evt = await unitOfWork.Calendar.FindEventAsync(eventId, ct);
        if (evt is null) return Result<bool>.Fail("event.not_found", "المناسبة مش موجودة.");

        var rsvp = await unitOfWork.Calendar.FindRsvpAsync(eventId, memberId, ct);
        if (rsvp is null)
        {
            await unitOfWork.Calendar.AddRsvpAsync(new Rsvp
            {
                Id = Guid.NewGuid(), EventId = eventId, MemberId = memberId,
                Answer = answer, Headcount = Math.Clamp(headcount, 1, 20), UpdatedAt = clock.UtcNow
            }, ct);
        }
        else
        {
            rsvp.Answer = answer;
            rsvp.Headcount = Math.Clamp(headcount, 1, 20);
            rsvp.UpdatedAt = clock.UtcNow;
        }

        await unitOfWork.SaveChangesAsync(ct);

        // The organiser is the one who needs to know the count moved.
        if (evt.CreatedById != memberId)
        {
            var who = await unitOfWork.Members.FindNameAsync(memberId, ct) ?? "";
            var answerLabel = answer switch { RsvpAnswer.Yes => "جاي", RsvpAnswer.No => "مش جاي", _ => "ممكن" };
            await Notifications.Notifier.ToOneAsync(unitOfWork, clock, evt.CreatedById,
                NotificationKind.RsvpChange, "calendar",
                $"{who} قال {answerLabel} على {evt.Title}", $"العدد: {Math.Clamp(headcount, 1, 20)}", evt.Id, ct);
            await unitOfWork.SaveChangesAsync(ct);
        }

        return Result<bool>.Ok(true);
    }

    public async Task<Result<bool>> CancelEventAsync(Guid actorId, bool isAdmin, Guid eventId, CancellationToken ct)
    {
        var evt = await unitOfWork.Calendar.FindEventAsync(eventId, ct);
        if (evt is null) return Result<bool>.Fail("event.not_found", "المناسبة مش موجودة.");
        if (!isAdmin && evt.CreatedById != actorId) return Result<bool>.Fail("event.forbidden", "مش من حقك تلغي المناسبة دي.");
        evt.Cancel(clock.UtcNow);
        await unitOfWork.SaveChangesAsync(ct);
        return Result<bool>.Ok(true);
    }

    private static EventDto ToDto(EventRow e) =>
        new(e.Id, e.Title, e.StartsAt, e.Place, e.Kind.ToString(), e.CreatorName,
            e.Yes, e.No, e.Maybe, e.Headcount, e.ViewerAnswer, e.Cancelled);
}
