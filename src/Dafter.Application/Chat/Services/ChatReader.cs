using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Chat;
using Dafter.Domain.Common;

using Dafter.Application.Chat.Interfaces;

namespace Dafter.Application.Chat;

public sealed class ChatReader(IUnitOfWork unitOfWork, IClock clock) : IChatReader
{
    public async Task<IReadOnlyList<MessageDto>> ListAsync(Guid viewerId, bool isAdmin, DateTimeOffset? before, int take, CancellationToken ct)
    {
        take = Math.Clamp(take, 1, 100);
        var rows = await unitOfWork.Chat.ListAsync(before, take, ct);
        var now = clock.UtcNow;

        return rows.Select(m =>
        {
            var canDelete = m.DeletedAt is null &&
                            (isAdmin || (m.AuthorId == viewerId && now - m.CreatedAt <= Message.SelfDeleteWindow));
            return new MessageDto(m.Id, m.AuthorId, m.AuthorName,
                m.DeletedAt is null ? m.Body : "", m.CreatedAt, m.ReplyToId,
                m.ReplyPreview, m.Reactions, m.DeletedAt is not null, m.DeletedByAdmin, canDelete,
                m.AuthorId == viewerId ? m.CreatedAt + Message.SelfDeleteWindow : null);
        }).ToList();
    }
}
