using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Chat;
using Dafter.Domain.Common;

using Dafter.Application.Chat.Interfaces;

namespace Dafter.Application.Chat;

public sealed class DeleteMessageHandler(IUnitOfWork unitOfWork, IClock clock) : IDeleteMessageHandler
{
    public async Task<Result<bool>> HandleAsync(Guid actorId, bool isAdmin, Guid messageId, CancellationToken ct)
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

    public async Task<IReadOnlyList<object>> LogAsync(int take, CancellationToken ct) =>
        (await unitOfWork.Chat.LogAsync(take, ct)).Cast<object>().ToList();
}
