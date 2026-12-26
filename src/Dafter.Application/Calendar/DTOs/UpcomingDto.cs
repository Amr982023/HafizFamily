using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Calendar;

namespace Dafter.Application.Calendar;

public sealed record UpcomingDto(IReadOnlyList<EventDto> Events, IReadOnlyList<BirthdayDto> Birthdays);
