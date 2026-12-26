using Dafter.Application.Abstractions;
using Dafter.Application.Chat.Interfaces;
using Dafter.Application.Common;
using Dafter.Domain.Chat;
using Dafter.Domain.Common;
using Dafter.Domain.Notifications;

namespace Dafter.Application.Chat;

/// <summary>
/// The chat, all of it: reading the room, writing in it, reactions, taking a message back, and the
/// admin's moderation trail. The controller holds this one service; the work goes through the unit of work.
/// </summary>
public sealed class ChatService(IUnitOfWork unitOfWork, IClock clock) : IChatService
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

    public async Task<Result<Guid>> SendAsync(Guid authorId, string body, Guid? replyToId, CancellationToken ct)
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

    public async Task<Result<bool>> ReactAsync(Guid memberId, Guid messageId, string emoji, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(emoji)) return Result<bool>.Fail("reaction.empty", "اختار تفاعل.");
        var existing = await unitOfWork.Chat.FindReactionAsync(messageId, memberId, emoji, ct);
        if (existing is not null)
        {
            unitOfWork.Chat.RemoveReaction(existing);
            await unitOfWork.SaveChangesAsync(ct);
            return Result<bool>.Ok(false);
        }

        await unitOfWork.Chat.AddReactionAsync(new MessageReaction
        {
            Id = Guid.NewGuid(), MessageId = messageId, MemberId = memberId, Emoji = emoji, CreatedAt = clock.UtcNow
        }, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return Result<bool>.Ok(true);
    }

    public async Task<Result<bool>> DeleteAsync(Guid actorId, bool isAdmin, Guid messageId, CancellationToken ct)
    {
        var message = await unitOfWork.Chat.FindMessageAsync(messageId, ct);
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
            await unitOfWork.Chat.AddLogAsync(new ModerationLog
            {
                Id = Guid.NewGuid(), ActorId = actorId, Action = "message.delete",
                TargetType = "message", TargetId = messageId,
                Detail = "admin deleted another member's message", CreatedAt = clock.UtcNow
            }, ct);

        await unitOfWork.SaveChangesAsync(ct);
        return Result<bool>.Ok(true);
    }

    public async Task<IReadOnlyList<ModerationRow>> LogAsync(int take, CancellationToken ct) =>
        await unitOfWork.Chat.LogAsync(take, ct);
}
