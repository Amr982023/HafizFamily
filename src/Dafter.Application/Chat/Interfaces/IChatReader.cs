using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Chat;

namespace Dafter.Application.Chat.Interfaces;

public interface IChatReader
{
    Task<IReadOnlyList<MessageDto>> ListAsync(Guid viewerId, bool isAdmin, DateTimeOffset? before, int take, CancellationToken ct);
}
