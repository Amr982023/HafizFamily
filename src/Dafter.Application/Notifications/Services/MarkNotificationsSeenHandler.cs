using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Application.Notifications.Interfaces;
using Dafter.Domain.Common;

namespace Dafter.Application.Notifications;

public sealed class MarkNotificationsSeenHandler(IUnitOfWork unitOfWork, IClock clock) : IMarkNotificationsSeenHandler
{
    public async Task<Result<int>> HandleAsync(Guid memberId, CancellationToken ct)
    {
        var member = await unitOfWork.Members.FindAsync(memberId, ct);
        if (member is null) return Result<int>.Fail("member.not_found", "مفيش حساب.");

        member.MarkNotificationsSeen(clock.UtcNow);
        unitOfWork.Members.Update(member);
        await unitOfWork.SaveChangesAsync(ct);
        return Result<int>.Ok(0);
    }
}
