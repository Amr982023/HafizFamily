using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Application.Calendar.Interfaces;
using Dafter.Domain.Calendar;
using Dafter.Domain.Common;
using Dafter.Domain.Notifications;

namespace Dafter.Application.Calendar;

public sealed class EventWriteHandler(IUnitOfWork unitOfWork, IClock clock) : IEventWriteHandler
{
    public async Task<Result<Guid>> CreateAsync(Guid authorId, string title, DateTimeOffset startsAt, string? place, EventKind kind, CancellationToken ct)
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

    public async Task<Result<bool>> CancelAsync(Guid actorId, bool isAdmin, Guid eventId, CancellationToken ct)
    {
        var evt = await unitOfWork.Calendar.FindEventAsync(eventId, ct);
        if (evt is null) return Result<bool>.Fail("event.not_found", "المناسبة مش موجودة.");
        if (!isAdmin && evt.CreatedById != actorId) return Result<bool>.Fail("event.forbidden", "مش من حقك تلغي المناسبة دي.");
        evt.Cancel(clock.UtcNow);
        await unitOfWork.SaveChangesAsync(ct);
        return Result<bool>.Ok(true);
    }
}
