using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Chat;

namespace Dafter.Application.Chat.Interfaces;

public interface ISendMessageHandler
{
    Task<Result<Guid>> HandleAsync(Guid authorId, string body, Guid? replyToId, CancellationToken ct);
}
