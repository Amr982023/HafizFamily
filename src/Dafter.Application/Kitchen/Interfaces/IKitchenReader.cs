using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Kitchen;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Kitchen.Interfaces;

public interface IKitchenReader
{
    Task<IReadOnlyList<DishDto>> ListAsync(Guid viewerId, string? weekKey, Dafter.Application.Common.SectionFilter? filter, CancellationToken ct);
    Task<DishDto?> WinnerAsync(string weekKey, CancellationToken ct);
}
