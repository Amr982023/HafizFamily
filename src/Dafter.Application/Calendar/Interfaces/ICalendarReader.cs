using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Calendar;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Calendar.Interfaces;

public interface ICalendarReader
{
    Task<IReadOnlyList<EventDto>> MonthAsync(Guid viewerId, int year, int month, int? day, Guid? memberId, CancellationToken ct);
    Task<IReadOnlyList<BirthdayDto>> BirthdaysAsync(int withinDays, CancellationToken ct);
    Task<UpcomingDto> UpcomingAsync(Guid viewerId, CancellationToken ct);
}
