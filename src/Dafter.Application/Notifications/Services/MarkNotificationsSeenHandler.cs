using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Notifications;
using Microsoft.EntityFrameworkCore;

using Dafter.Application.Notifications.Interfaces;

namespace Dafter.Application.Notifications;

public sealed class MarkNotificationsSeenHandler(IAppDbContext db, IClock clock) : IMarkNotificationsSeenHandler
{
    public async Task<Result<int>> HandleAsync(Guid memberId, CancellationToken ct)
    {
        var member = await db.Members.FirstOrDefaultAsync(m => m.Id == memberId, ct);
        if (member is null) return Result<int>.Fail("member.not_found", "مفيش حساب.");

        member.MarkNotificationsSeen(clock.UtcNow);
        await db.SaveChangesAsync(ct);
        return Result<int>.Ok(0);
    }
}
