using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Directory;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Directory.Interfaces;

public interface ITrustWriteHandler
{
    Task<Result<Guid>> CreateAsync(Guid memberId, TrustCategory category, string name, string? area, string? phone, string? note, CancellationToken ct);
}
