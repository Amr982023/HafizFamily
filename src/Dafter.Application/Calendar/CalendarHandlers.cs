using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Calendar;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Calendar;

public sealed record EventDto(Guid Id, string Title, DateTimeOffset StartsAt, string? Place, string Kind,
    string CreatedByName, int Yes, int No, int Maybe, int Headcount, string? MyAnswer, bool Cancelled);

public sealed record BirthdayDto(Guid MemberId, string Name, DateOnly BirthDate, int Turning);

public sealed record UpcomingDto(IReadOnlyList<EventDto> Events, IReadOnlyList<BirthdayDto> Birthdays);

public sealed class CalendarReader(IAppDbContext db, IClock clock)
{
    public async Task<IReadOnlyList<EventDto>> MonthAsync(Guid viewerId, int year, int month, CancellationToken ct)
    {
        var from = new DateTimeOffset(new DateTime(year, month, 1, 0, 0, 0, DateTimeKind.Utc));
        var to = from.AddMonths(1);

        return await db.Events.Where(e => e.StartsAt >= from && e.StartsAt < to)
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

public sealed class EventWriteHandler(IAppDbContext db, IClock clock)
{
    public async Task<Result<Guid>> CreateAsync(Guid authorId, string title, DateTimeOffset startsAt, string? place, EventKind kind, CancellationToken ct)
    {
        if (startsAt < clock.UtcNow.AddDays(-1)) return Result<Guid>.Fail("event.past", "التاريخ ده فات.");
        var evt = new Event(Guid.NewGuid(), title, startsAt, place, kind, authorId, clock.UtcNow);
        db.Events.Add(evt);
        await db.SaveChangesAsync(ct);
        return Result<Guid>.Ok(evt.Id);
    }

    public async Task<Result<bool>> RsvpAsync(Guid memberId, Guid eventId, RsvpAnswer answer, int headcount, CancellationToken ct)
    {
        var evt = await db.Events.FirstOrDefaultAsync(e => e.Id == eventId, ct);
        if (evt is null) return Result<bool>.Fail("event.not_found", "المناسبة مش موجودة.");

        var rsvp = await db.Rsvps.FirstOrDefaultAsync(r => r.EventId == eventId && r.MemberId == memberId, ct);
        if (rsvp is null)
        {
            db.Rsvps.Add(new Rsvp
            {
                Id = Guid.NewGuid(), EventId = eventId, MemberId = memberId,
                Answer = answer, Headcount = Math.Clamp(headcount, 1, 20), UpdatedAt = clock.UtcNow
            });
        }
        else
        {
            rsvp.Answer = answer;
            rsvp.Headcount = Math.Clamp(headcount, 1, 20);
            rsvp.UpdatedAt = clock.UtcNow;
        }

        await db.SaveChangesAsync(ct);
        return Result<bool>.Ok(true);
    }

    public async Task<Result<bool>> CancelAsync(Guid actorId, bool isAdmin, Guid eventId, CancellationToken ct)
    {
        var evt = await db.Events.FirstOrDefaultAsync(e => e.Id == eventId, ct);
        if (evt is null) return Result<bool>.Fail("event.not_found", "المناسبة مش موجودة.");
        if (!isAdmin && evt.CreatedById != actorId) return Result<bool>.Fail("event.forbidden", "مش من حقك تلغي المناسبة دي.");
        evt.Cancel(clock.UtcNow);
        await db.SaveChangesAsync(ct);
        return Result<bool>.Ok(true);
    }
}
