using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Chat;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Chat;

public sealed record MessageDto(Guid Id, Guid AuthorId, string AuthorName, string Body, DateTimeOffset CreatedAt,
    Guid? ReplyToId, string? ReplyPreview, IReadOnlyList<string> Reactions, bool Deleted, bool DeletedByAdmin,
    bool CanDelete, DateTimeOffset? DeleteDeadline);

public sealed class ChatReader(IAppDbContext db, IClock clock)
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

public sealed class SendMessageHandler(IAppDbContext db, IClock clock)
{
    public async Task<Result<Guid>> HandleAsync(Guid authorId, string body, Guid? replyToId, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(body)) return Result<Guid>.Fail("message.empty", "اكتب حاجة.");
        if (body.Length > 2000) return Result<Guid>.Fail("message.too_long", "الرسالة طويلة أوي.");
        if (replyToId is not null && !await db.Messages.AnyAsync(m => m.Id == replyToId, ct))
            return Result<Guid>.Fail("message.reply_missing", "الرسالة اللي بترد عليها مش موجودة.");

        var message = new Message(Guid.NewGuid(), authorId, body, replyToId, clock.UtcNow);
        db.Messages.Add(message);
        await db.SaveChangesAsync(ct);

        // A reply is the one chat event worth a notification: it is addressed to someone.
        if (replyToId is not null)
        {
            var replied = await db.Messages.Where(m => m.Id == replyToId)
                .Select(m => new { m.AuthorId }).FirstOrDefaultAsync(ct);
            if (replied is not null && replied.AuthorId != authorId)
            {
                var sender = await db.Members.Where(m => m.Id == authorId).Select(m => m.FullName).FirstOrDefaultAsync(ct) ?? "";
                Dafter.Application.Notifications.Notifier.ToOne(db, clock, replied.AuthorId,
                    Dafter.Domain.Notifications.NotificationKind.ChatReply, "chat",
                    $"{sender} رد عليك في الدردشة",
                    message.Body.Length > 120 ? message.Body[..120] : message.Body, message.Id);
                await db.SaveChangesAsync(ct);
            }
        }

        return Result<Guid>.Ok(message.Id);
    }
}

public sealed class ReactToMessageHandler(IAppDbContext db, IClock clock)
{
    public async Task<Result<bool>> HandleAsync(Guid memberId, Guid messageId, string emoji, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(emoji)) return Result<bool>.Fail("reaction.empty", "اختار تفاعل.");
        var existing = await db.MessageReactions.FirstOrDefaultAsync(r => r.MessageId == messageId && r.MemberId == memberId && r.Emoji == emoji, ct);
        if (existing is not null)
        {
            db.MessageReactions.Remove(existing);
            await db.SaveChangesAsync(ct);
            return Result<bool>.Ok(false);
        }

        db.MessageReactions.Add(new MessageReaction { Id = Guid.NewGuid(), MessageId = messageId, MemberId = memberId, Emoji = emoji, CreatedAt = clock.UtcNow });
        await db.SaveChangesAsync(ct);
        return Result<bool>.Ok(true);
    }
}

public sealed class DeleteMessageHandler(IAppDbContext db, IClock clock)
{
    public async Task<Result<bool>> HandleAsync(Guid actorId, bool isAdmin, Guid messageId, CancellationToken ct)
    {
        var message = await db.Messages.FirstOrDefaultAsync(m => m.Id == messageId, ct);
        if (message is null) return Result<bool>.Fail("message.not_found", "الرسالة مش موجودة.");
        if (!message.CanBeDeletedBy(actorId, isAdmin, clock.UtcNow))
            return Result<bool>.Fail("message.window_closed", "الخمس دقايق خلصت. مش هينفع تمسحها.");

        try
        {
            message.Delete(actorId, isAdmin && message.AuthorId != actorId, clock.UtcNow);
        }
        catch (Domain.DomainException ex)
        {
            return Result<bool>.Fail(ex.Code, ex.Message);
        }

        if (isAdmin && message.AuthorId != actorId)
            db.ModerationLog.Add(new ModerationLog
            {
                Id = Guid.NewGuid(), ActorId = actorId, Action = "message.delete",
                TargetType = "message", TargetId = messageId,
                Detail = "admin deleted another member's message", CreatedAt = clock.UtcNow
            });

        await db.SaveChangesAsync(ct);
        return Result<bool>.Ok(true);
    }

    public async Task<IReadOnlyList<object>> LogAsync(int take, CancellationToken ct) =>
        await db.ModerationLog.OrderByDescending(l => l.CreatedAt).Take(take)
            .Select(l => (object)new { l.Id, l.Action, l.TargetType, l.TargetId, l.Detail, l.CreatedAt })
            .ToListAsync(ct);
}
