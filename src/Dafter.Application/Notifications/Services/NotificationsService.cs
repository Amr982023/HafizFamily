using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Application.Notifications.Interfaces;
using Dafter.Domain.Common;

namespace Dafter.Application.Notifications;

public sealed class NotificationsService(IUnitOfWork unitOfWork, IClock clock) : INotificationsService
{
    public async Task<NotificationFeed> FeedAsync(Guid memberId, int take, CancellationToken ct)
    {
        take = Math.Clamp(take, 1, 50);
        var member = await unitOfWork.Members.FindAsync(memberId, ct);
        var seenAt = member?.NotificationsSeenAt;

        var rows = await unitOfWork.Notifications.FeedAsync(memberId, seenAt, take, ct);
        var items = rows.Select(n => new NotificationDto(n.Id, n.Kind.ToString(), n.Section, n.Title, n.Body,
            n.TargetId, n.CreatedAt, n.Unread)).ToList();

        var unread = await unitOfWork.Notifications.UnreadCountAsync(memberId, seenAt, ct);
        return new NotificationFeed(items, unread);
    }

    public async Task<Result<int>> MarkSeenAsync(Guid memberId, CancellationToken ct)
    {
        var member = await unitOfWork.Members.FindAsync(memberId, ct);
        if (member is null) return Result<int>.Fail("member.not_found", "مفيش حساب.");

        member.MarkNotificationsSeen(clock.UtcNow);
        unitOfWork.Members.Update(member);
        await unitOfWork.SaveChangesAsync(ct);
        return Result<int>.Ok(0);
    }
}
