using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Calendar;
using Microsoft.EntityFrameworkCore;

using Dafter.Application.Calendar.Interfaces;

namespace Dafter.Application.Calendar;

public sealed class EventWriteHandler(IAppDbContext db, IClock clock) : IEventWriteHandler
{
    public async Task<Result<Guid>> CreateAsync(Guid authorId, string title, DateTimeOffset startsAt, string? place, EventKind kind, CancellationToken ct)
    {
        if (startsAt < clock.UtcNow.AddDays(-1)) return Result<Guid>.Fail("event.past", "التاريخ ده فات.");
        var evt = new Event(Guid.NewGuid(), title, startsAt, place, kind, authorId, clock.UtcNow);
        db.Events.Add(evt);
        await db.SaveChangesAsync(ct);

        await Dafter.Application.Notifications.Notifier.FanOutAsync(db, clock,
            Dafter.Domain.Notifications.NotificationKind.EventNew, "calendar",
            $"مناسبة جديدة: {evt.Title}",
            $"{evt.StartsAt:yyyy-MM-dd HH:mm}{(string.IsNullOrWhiteSpace(evt.Place) ? "" : " · " + evt.Place)}",
            evt.Id, authorId, ct);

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

        // The organiser is the one who needs to know the count moved.
        if (evt.CreatedById != memberId)
        {
            var who = await db.Members.Where(m => m.Id == memberId).Select(m => m.FullName).FirstOrDefaultAsync(ct) ?? "";
            var answerLabel = answer switch { RsvpAnswer.Yes => "جاي", RsvpAnswer.No => "مش جاي", _ => "ممكن" };
            Dafter.Application.Notifications.Notifier.ToOne(db, clock, evt.CreatedById,
                Dafter.Domain.Notifications.NotificationKind.RsvpChange, "calendar",
                $"{who} قال {answerLabel} على {evt.Title}", $"العدد: {Math.Clamp(headcount, 1, 20)}", evt.Id);
            await db.SaveChangesAsync(ct);
        }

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
