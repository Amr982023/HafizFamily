using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Application.Notifications.Interfaces;
using Dafter.Domain.Common;
using Dafter.Domain.Notifications;

namespace Dafter.Application.Notifications;

public sealed class NotificationReader(IUnitOfWork unitOfWork, IClock clock) : INotificationReader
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
}
