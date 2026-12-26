using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Directory;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Directory.Interfaces;

public interface IDirectoryReader
{
    Task<IReadOnlyList<TrustEntryDto>> TrustAsync(string? category, CancellationToken ct);
    Task<IReadOnlyList<NumberDto>> NumbersAsync(bool isAdmin, Guid? memberId, CancellationToken ct);
    Task<IReadOnlyList<MapPinDto>> MapAsync(CancellationToken ct);
}
