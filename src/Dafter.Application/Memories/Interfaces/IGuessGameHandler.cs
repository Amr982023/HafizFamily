using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Memories;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Memories.Interfaces;

public interface IGuessGameHandler
{
    Task<Result<Guid>> OpenAsync(Guid authorId, Guid imageId, string? hint, CancellationToken ct);
    Task<Result<bool>> GuessAsync(Guid memberId, Guid gameId, string text, CancellationToken ct);
    Task<Result<string>> RevealAsync(Guid actorId, bool isAdmin, Guid gameId, string answer, CancellationToken ct);
}
