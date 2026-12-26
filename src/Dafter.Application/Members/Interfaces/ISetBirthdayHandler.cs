using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Members.Interfaces;

public interface ISetBirthdayHandler
{
    Task<Result<DateOnly>> HandleAsync(Guid memberId, DateOnly? birthDate, CancellationToken ct);
}
