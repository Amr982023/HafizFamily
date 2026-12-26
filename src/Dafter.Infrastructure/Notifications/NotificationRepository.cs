using Dafter.Domain.Members;
using Dafter.Domain.Notifications;
using Dafter.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Infrastructure.Notifications;

public sealed class NotificationRepository(AppDbContext db) : GenericRepository<Notification>(db), INotificationRepository
{
    public async Task<IReadOnlyList<Guid>> ActiveMemberIdsAsync(Guid? exceptMemberId, CancellationToken ct)
    {
        var query = db.Members.Where(m => m.Status == MemberStatus.Active);
        if (exceptMemberId is not null) query = query.Where(m => m.Id != exceptMemberId.Value);
        return await query.Select(m => m.Id).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Guid>> AdminMemberIdsAsync(CancellationToken ct) =>
        await db.Members.Where(m => m.Role == MemberRole.Admin).Select(m => m.Id).ToListAsync(ct);

    public async Task<IReadOnlyList<NotificationRow>> FeedAsync(Guid memberId, DateTimeOffset? seenAt, int take, CancellationToken ct) =>
        await db.Notifications.Where(n => n.MemberId == memberId)
            .OrderByDescending(n => n.CreatedAt).Take(take)
            .Select(n => new NotificationRow(n.Id, n.Kind, n.Section, n.Title, n.Body, n.TargetId,
                n.CreatedAt, seenAt == null || n.CreatedAt > seenAt.Value))
            .ToListAsync(ct);

    public Task<int> UnreadCountAsync(Guid memberId, DateTimeOffset? seenAt, CancellationToken ct) =>
        db.Notifications.CountAsync(n => n.MemberId == memberId && (seenAt == null || n.CreatedAt > seenAt.Value), ct);
}
