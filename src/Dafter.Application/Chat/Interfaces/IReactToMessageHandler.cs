using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Chat;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Chat.Interfaces;

public interface IReactToMessageHandler
{
    Task<Result<bool>> HandleAsync(Guid memberId, Guid messageId, string emoji, CancellationToken ct);
}
