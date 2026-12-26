using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Calendar;

namespace Dafter.Application.Calendar;

/// <summary>One entry on the calendar. A birthday is drawn from the member's own date, so its id is
/// the member's id, it carries the age they turn, and it is never answered or cancelled.</summary>
public sealed record EventDto(Guid Id, string Title, DateTimeOffset StartsAt, string? Place, string Kind,
    string CreatedByName, int Yes, int No, int Maybe, int Headcount, string? MyAnswer, bool Cancelled,
    int? Turning = null);
