using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Chat;
using Microsoft.EntityFrameworkCore;

using Dafter.Application.Chat.Interfaces;

namespace Dafter.Application.Chat;

public sealed class DeleteMessageHandler(IAppDbContext db, IClock clock) : IDeleteMessageHandler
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
