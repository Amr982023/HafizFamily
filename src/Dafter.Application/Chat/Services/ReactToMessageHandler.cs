using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Chat;
using Dafter.Domain.Common;

using Dafter.Application.Chat.Interfaces;

namespace Dafter.Application.Chat;

public sealed class ReactToMessageHandler(IUnitOfWork unitOfWork, IClock clock) : IReactToMessageHandler
{
    public async Task<Result<bool>> HandleAsync(Guid memberId, Guid messageId, string emoji, CancellationToken ct)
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
}
