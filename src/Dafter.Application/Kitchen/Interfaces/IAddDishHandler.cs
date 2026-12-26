using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Kitchen;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Kitchen.Interfaces;

public interface IAddDishHandler
{
    Task<Result<Guid>> HandleAsync(Guid ownerId, string name, Guid imageId, string? note, CancellationToken ct);
}
