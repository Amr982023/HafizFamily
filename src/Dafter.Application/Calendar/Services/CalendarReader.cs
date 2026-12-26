using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Calendar;
using Microsoft.EntityFrameworkCore;

using Dafter.Application.Calendar.Interfaces;

namespace Dafter.Application.Calendar;

public sealed class CalendarReader(IAppDbContext db, IClock clock) : ICalendarReader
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

        var query = db.Events.Where(e => e.StartsAt >= from && e.StartsAt < to);

        // "المناسبات اللي فلان فيها": either he created it or he answered on it.
        if (memberId is not null)
            query = query.Where(e => e.CreatedById == memberId.Value ||
                                     db.Rsvps.Any(r => r.EventId == e.Id && r.MemberId == memberId.Value));

        return await query
            .OrderBy(e => e.StartsAt)
            .Select(e => new EventDto(e.Id, e.Title, e.StartsAt, e.Place, e.Kind.ToString(),
                db.Members.Where(m => m.Id == e.CreatedById).Select(m => m.FullName).FirstOrDefault() ?? "",
                db.Rsvps.Count(r => r.EventId == e.Id && r.Answer == RsvpAnswer.Yes),
                db.Rsvps.Count(r => r.EventId == e.Id && r.Answer == RsvpAnswer.No),
                db.Rsvps.Count(r => r.EventId == e.Id && r.Answer == RsvpAnswer.Maybe),
                db.Rsvps.Where(r => r.EventId == e.Id && r.Answer == RsvpAnswer.Yes).Sum(r => (int?)r.Headcount) ?? 0,
                db.Rsvps.Where(r => r.EventId == e.Id && r.MemberId == viewerId).Select(r => r.Answer.ToString()).FirstOrDefault(),
                e.CancelledAt != null))
            .ToListAsync(ct);
    }

    /// <summary>Birthdays come from member profiles, so nobody enters them twice.</summary>
    public async Task<IReadOnlyList<BirthdayDto>> BirthdaysAsync(int withinDays, CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(clock.UtcNow.UtcDateTime);
        var members = await db.Members.Where(m => m.BirthDate != null && m.Status == Domain.Members.MemberStatus.Active)
            .Select(m => new { m.Id, m.FullName, m.BirthDate }).ToListAsync(ct);

        return members
            .Select(m =>
            {
                var birth = m.BirthDate!.Value;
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
        var now = clock.UtcNow;
        var events = await db.Events.Where(e => e.StartsAt >= now && e.CancelledAt == null)
            .OrderBy(e => e.StartsAt).Take(10)
            .Select(e => new EventDto(e.Id, e.Title, e.StartsAt, e.Place, e.Kind.ToString(),
                "", 0, 0, 0, 0, null, false)).ToListAsync(ct);
        return new UpcomingDto(events, await BirthdaysAsync(60, ct));
    }
}
