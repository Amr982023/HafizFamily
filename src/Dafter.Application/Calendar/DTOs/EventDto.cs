using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Calendar;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Calendar;

public sealed record EventDto(Guid Id, string Title, DateTimeOffset StartsAt, string? Place, string Kind,
    string CreatedByName, int Yes, int No, int Maybe, int Headcount, string? MyAnswer, bool Cancelled);
