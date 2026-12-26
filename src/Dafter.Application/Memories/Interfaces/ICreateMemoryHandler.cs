using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Memories;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Memories.Interfaces;

public interface ICreateMemoryHandler
{
    Task<Result<Guid>> HandleAsync(Guid authorId, int year, int? month, int? day, string title, string body,
        IReadOnlyList<Guid>? imageIds, CancellationToken ct);
}
