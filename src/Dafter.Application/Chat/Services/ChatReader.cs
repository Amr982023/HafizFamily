using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Chat;
using Microsoft.EntityFrameworkCore;

using Dafter.Application.Chat.Interfaces;

namespace Dafter.Application.Chat;

public sealed class ChatReader(IAppDbContext db, IClock clock) : IChatReader
{
    public async Task<IReadOnlyList<MessageDto>> ListAsync(Guid viewerId, bool isAdmin, DateTimeOffset? before, int take, CancellationToken ct)
    {
        take = Math.Clamp(take, 1, 100);
        var query = db.Messages.AsQueryable();
        if (before is not null) query = query.Where(m => m.CreatedAt < before);

        var rows = await query.OrderByDescending(m => m.CreatedAt).Take(take)
            .Select(m => new
            {
                m.Id, m.AuthorId, m.Body, m.CreatedAt, m.ReplyToId, m.DeletedAt, m.DeletedByAdmin,
                AuthorName = db.Members.Where(x => x.Id == m.AuthorId).Select(x => x.FullName).FirstOrDefault() ?? "",
                ReplyPreview = db.Messages.Where(r => r.Id == m.ReplyToId).Select(r => r.Body).FirstOrDefault(),
                Reactions = db.MessageReactions.Where(r => r.MessageId == m.Id).Select(r => r.Emoji).ToList()
            })
            .ToListAsync(ct);

        var now = clock.UtcNow;
        return rows.Select(m =>
        {
            var canDelete = m.DeletedAt is null &&
                            (isAdmin || (m.AuthorId == viewerId && now - m.CreatedAt <= Message.SelfDeleteWindow));
            return new MessageDto(m.Id, m.AuthorId, m.AuthorName,
                m.DeletedAt is null ? m.Body : "", m.CreatedAt, m.ReplyToId,
                m.ReplyPreview, m.Reactions, m.DeletedAt is not null, m.DeletedByAdmin, canDelete,
                m.AuthorId == viewerId ? m.CreatedAt + Message.SelfDeleteWindow : null);
        }).OrderBy(m => m.CreatedAt).ToList();
    }
}
