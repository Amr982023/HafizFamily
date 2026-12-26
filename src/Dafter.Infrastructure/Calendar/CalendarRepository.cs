using Dafter.Domain.Calendar;
using Dafter.Domain.Members;
using Dafter.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Infrastructure.Calendar;

public sealed class CalendarRepository(AppDbContext db) : ICalendarRepository
{
    public async Task<IReadOnlyList<EventRow>> MonthAsync(DateTimeOffset from, DateTimeOffset to, Guid? memberId, Guid viewerId, CancellationToken ct)
    {
        var query = db.Events.Where(e => e.StartsAt >= from && e.StartsAt < to);

        // "المناسبات اللي فلان فيها": either he created it or he answered on it.
        if (memberId is not null)
            query = query.Where(e => e.CreatedById == memberId.Value ||
                                     db.Rsvps.Any(r => r.EventId == e.Id && r.MemberId == memberId.Value));

        return await query
            .OrderBy(e => e.StartsAt)
            .Select(e => new EventRow(e.Id, e.Title, e.StartsAt, e.Place, e.Kind,
                db.Members.Where(m => m.Id == e.CreatedById).Select(m => m.FullName).FirstOrDefault() ?? "",
                db.Rsvps.Count(r => r.EventId == e.Id && r.Answer == RsvpAnswer.Yes),
                db.Rsvps.Count(r => r.EventId == e.Id && r.Answer == RsvpAnswer.No),
                db.Rsvps.Count(r => r.EventId == e.Id && r.Answer == RsvpAnswer.Maybe),
                db.Rsvps.Where(r => r.EventId == e.Id && r.Answer == RsvpAnswer.Yes).Sum(r => (int?)r.Headcount) ?? 0,
                db.Rsvps.Where(r => r.EventId == e.Id && r.MemberId == viewerId).Select(r => r.Answer.ToString()).FirstOrDefault(),
                e.CancelledAt != null))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<EventRow>> UpcomingAsync(DateTimeOffset now, int take, CancellationToken ct) =>
        await db.Events.Where(e => e.StartsAt >= now && e.CancelledAt == null)
            .OrderBy(e => e.StartsAt).Take(take)
            .Select(e => new EventRow(e.Id, e.Title, e.StartsAt, e.Place, e.Kind, "", 0, 0, 0, 0, null, false))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<MemberBirthdayRow>> BirthdaysAsync(CancellationToken ct) =>
        await db.Members.Where(m => m.BirthDate != null && m.Status == MemberStatus.Active)
            .Select(m => new MemberBirthdayRow(m.Id, m.FullName, m.BirthDate!.Value))
            .ToListAsync(ct);

    public Task<Event?> FindEventAsync(Guid eventId, CancellationToken ct) =>
        db.Events.FirstOrDefaultAsync(e => e.Id == eventId, ct);

    public Task<Rsvp?> FindRsvpAsync(Guid eventId, Guid memberId, CancellationToken ct) =>
        db.Rsvps.FirstOrDefaultAsync(r => r.EventId == eventId && r.MemberId == memberId, ct);

    public async Task AddEventAsync(Event evt, CancellationToken ct) => await db.Events.AddAsync(evt, ct);

    public async Task AddRsvpAsync(Rsvp rsvp, CancellationToken ct) => await db.Rsvps.AddAsync(rsvp, ct);
}
