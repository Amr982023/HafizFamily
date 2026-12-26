using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Chat;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Chat.Interfaces;

public interface IDeleteMessageHandler
{
    Task<Result<bool>> HandleAsync(Guid actorId, bool isAdmin, Guid messageId, CancellationToken ct);
    Task<IReadOnlyList<object>> LogAsync(int take, CancellationToken ct);
}
