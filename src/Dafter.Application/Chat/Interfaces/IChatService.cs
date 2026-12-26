using Dafter.Application.Common;
using Dafter.Domain.Chat;

namespace Dafter.Application.Chat.Interfaces;

/// <summary>
/// Everything the chat can do, in one place: read the room, write in it, react, take a message
/// back, and the admin's trail of what was taken back. One service per section, not a class per use case.
/// </summary>
public interface IChatService
{
    Task<IReadOnlyList<MessageDto>> ListAsync(Guid viewerId, bool isAdmin, DateTimeOffset? before, int take, CancellationToken ct);

    Task<Result<Guid>> SendAsync(Guid authorId, string body, Guid? replyToId, CancellationToken ct);

    Task<Result<bool>> ReactAsync(Guid memberId, Guid messageId, string emoji, CancellationToken ct);

    Task<Result<bool>> DeleteAsync(Guid actorId, bool isAdmin, Guid messageId, CancellationToken ct);

    Task<IReadOnlyList<ModerationRow>> LogAsync(int take, CancellationToken ct);
}
