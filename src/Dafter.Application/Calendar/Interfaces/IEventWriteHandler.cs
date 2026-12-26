using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Calendar;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Calendar.Interfaces;

public interface IEventWriteHandler
{
    Task<Result<Guid>> CreateAsync(Guid authorId, string title, DateTimeOffset startsAt, string? place, EventKind kind, CancellationToken ct);
    Task<Result<bool>> RsvpAsync(Guid memberId, Guid eventId, RsvpAnswer answer, int headcount, CancellationToken ct);
    Task<Result<bool>> CancelAsync(Guid actorId, bool isAdmin, Guid eventId, CancellationToken ct);
}
