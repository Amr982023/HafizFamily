using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Calendar;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Calendar;

public sealed record UpcomingDto(IReadOnlyList<EventDto> Events, IReadOnlyList<BirthdayDto> Birthdays);
