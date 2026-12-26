using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Chat;
using Dafter.Domain.Common;
using Dafter.Domain.Notifications;

using Dafter.Application.Chat.Interfaces;

namespace Dafter.Application.Chat;

public sealed class SendMessageHandler(IUnitOfWork unitOfWork, IClock clock) : ISendMessageHandler
{
    public async Task<Result<Guid>> HandleAsync(Guid authorId, string body, Guid? replyToId, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(body)) return Result<Guid>.Fail("message.empty", "اكتب حاجة.");
        if (body.Length > 2000) return Result<Guid>.Fail("message.too_long", "الرسالة طويلة أوي.");
        if (replyToId is not null && !await unitOfWork.Chat.AnyAsync(m => m.Id == replyToId, ct))
            return Result<Guid>.Fail("message.reply_missing", "الرسالة اللي بترد عليها مش موجودة.");

        var message = new Message(Guid.NewGuid(), authorId, body, replyToId, clock.UtcNow);
        await unitOfWork.Chat.AddAsync(message, ct);
        await unitOfWork.SaveChangesAsync(ct);

        // A reply is the one chat event worth a notification: it is addressed to someone.
        if (replyToId is not null)
        {
            var repliedAuthor = await unitOfWork.Chat.AuthorOfAsync(replyToId.Value, ct);
            if (repliedAuthor is not null && repliedAuthor != authorId)
            {
                var sender = await unitOfWork.Members.FindNameAsync(authorId, ct) ?? "";
                await Notifications.Notifier.ToOneAsync(unitOfWork, clock, repliedAuthor.Value,
                    NotificationKind.ChatReply, "chat",
                    $"{sender} رد عليك في الدردشة",
                    message.Body.Length > 120 ? message.Body[..120] : message.Body, message.Id, ct);
                await unitOfWork.SaveChangesAsync(ct);
            }
        }

        return Result<Guid>.Ok(message.Id);
    }
}
