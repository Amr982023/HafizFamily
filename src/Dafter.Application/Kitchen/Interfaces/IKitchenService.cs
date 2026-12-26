using Dafter.Application.Common;
using Dafter.Domain.Common;

namespace Dafter.Application.Kitchen.Interfaces;

/// <summary>The week's cooking vote: the dishes, adding one, voting, and the winners of past weeks.</summary>
public interface IKitchenService
{
    Task<IReadOnlyList<DishDto>> ListAsync(Guid viewerId, string? weekKey, SectionFilter? filter, CancellationToken ct);

    Task<DishDto?> WinnerAsync(string weekKey, CancellationToken ct);

    Task<IReadOnlyList<WeekWinner>> ArchiveAsync(int weeks, CancellationToken ct);

    Task<Result<Guid>> AddDishAsync(Guid ownerId, string name, Guid imageId, string? note, CancellationToken ct);

    Task<Result<int>> VoteAsync(Guid memberId, Guid dishId, CancellationToken ct);
}
