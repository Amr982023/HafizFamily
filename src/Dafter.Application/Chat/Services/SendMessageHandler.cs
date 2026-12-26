using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Chat;
using Microsoft.EntityFrameworkCore;

using Dafter.Application.Chat.Interfaces;

namespace Dafter.Application.Chat;

public sealed class SendMessageHandler(IAppDbContext db, IClock clock) : ISendMessageHandler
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
