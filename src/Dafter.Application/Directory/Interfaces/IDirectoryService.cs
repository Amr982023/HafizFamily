using Dafter.Application.Common;
using Dafter.Domain.Common;
using Dafter.Domain.Directory;

namespace Dafter.Application.Directory.Interfaces;

/// <summary>The family's numbers and their trusted people: who to call, and who vouched for them.</summary>
public interface IDirectoryService
{
    Task<IReadOnlyList<TrustEntryDto>> TrustAsync(string? category, CancellationToken ct);

    Task<IReadOnlyList<NumberDto>> NumbersAsync(Guid viewerId, bool isAdmin, Guid? memberId, CancellationToken ct);

    Task<IReadOnlyList<MapPinDto>> MapAsync(CancellationToken ct);

    Task<Result<Guid>> AddTrustAsync(Guid memberId, TrustCategory category, string name, string? area, string? phone, string? note, CancellationToken ct);
}
