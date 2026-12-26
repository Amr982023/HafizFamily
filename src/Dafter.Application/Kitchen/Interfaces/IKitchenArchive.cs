using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Kitchen;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Kitchen.Interfaces;

public interface IKitchenArchive
{
    Task<IReadOnlyList<WeekWinner>> WinnersAsync(int weeks, CancellationToken ct);
}
