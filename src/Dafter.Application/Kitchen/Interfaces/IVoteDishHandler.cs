using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Kitchen;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Kitchen.Interfaces;

public interface IVoteDishHandler
{
    Task<Result<int>> HandleAsync(Guid memberId, Guid dishId, CancellationToken ct);
}
