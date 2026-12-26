using Dafter.Domain.Chat;
using Dafter.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Infrastructure.Chat;

public sealed class ChatRepository(AppDbContext db) : GenericRepository<Message>(db), IChatRepository
{
    public async Task<IReadOnlyList<MessageRow>> ListAsync(DateTimeOffset? before, int take, CancellationToken ct)
    {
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

        return rows
            .OrderBy(m => m.CreatedAt)
            .Select(m => new MessageRow(m.Id, m.AuthorId, m.AuthorName, m.Body, m.CreatedAt, m.ReplyToId,
                m.ReplyPreview, m.Reactions, m.DeletedAt, m.DeletedByAdmin))
            .ToList();
    }

    public Task<Message?> FindMessageAsync(Guid messageId, CancellationToken ct) =>
        db.Messages.FirstOrDefaultAsync(m => m.Id == messageId, ct);

    public Task<Guid?> AuthorOfAsync(Guid messageId, CancellationToken ct) =>
        db.Messages.Where(m => m.Id == messageId).Select(m => (Guid?)m.AuthorId).FirstOrDefaultAsync(ct);

    public Task<MessageReaction?> FindReactionAsync(Guid messageId, Guid memberId, string emoji, CancellationToken ct) =>
        db.MessageReactions.FirstOrDefaultAsync(r => r.MessageId == messageId && r.MemberId == memberId && r.Emoji == emoji, ct);

    public async Task AddReactionAsync(MessageReaction reaction, CancellationToken ct) =>
        await db.MessageReactions.AddAsync(reaction, ct);

    public void RemoveReaction(MessageReaction reaction) => db.MessageReactions.Remove(reaction);

    public async Task AddLogAsync(ModerationLog log, CancellationToken ct) => await db.ModerationLog.AddAsync(log, ct);

    public async Task<IReadOnlyList<ModerationRow>> LogAsync(int take, CancellationToken ct) =>
        await db.ModerationLog.OrderByDescending(l => l.CreatedAt).Take(take)
            .Select(l => new ModerationRow(l.Id, l.Action, l.TargetType, l.TargetId, l.Detail, l.CreatedAt))
            .ToListAsync(ct);
}
