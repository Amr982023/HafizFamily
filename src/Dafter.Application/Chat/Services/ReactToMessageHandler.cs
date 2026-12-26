using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Chat;
using Microsoft.EntityFrameworkCore;

using Dafter.Application.Chat.Interfaces;

namespace Dafter.Application.Chat;

public sealed class ReactToMessageHandler(IAppDbContext db, IClock clock) : IReactToMessageHandler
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
