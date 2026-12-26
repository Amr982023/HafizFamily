using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Notifications;
using Microsoft.EntityFrameworkCore;

using Dafter.Application.Notifications.Interfaces;

namespace Dafter.Application.Notifications;

public sealed class NotificationReader(IAppDbContext db, IClock clock) : INotificationReader
{
    public async Task<NotificationFeed> FeedAsync(Guid memberId, int take, CancellationToken ct)
    {
        take = Math.Clamp(take, 1, 50);
        var seenAt = await db.Members.Where(m => m.Id == memberId).Select(m => m.NotificationsSeenAt).FirstOrDefaultAsync(ct);

        var items = await db.Notifications.Where(n => n.MemberId == memberId)
            .OrderByDescending(n => n.CreatedAt).Take(take)
            .Select(n => new NotificationDto(n.Id, n.Kind.ToString(), n.Section, n.Title, n.Body, n.TargetId,
                n.CreatedAt, seenAt == null || n.CreatedAt > seenAt.Value))
            .ToListAsync(ct);

        var unread = await db.Notifications.CountAsync(n => n.MemberId == memberId && (seenAt == null || n.CreatedAt > seenAt.Value), ct);
        return new NotificationFeed(items, unread);
    }
}
