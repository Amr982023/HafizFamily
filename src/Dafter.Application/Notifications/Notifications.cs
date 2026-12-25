using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Notifications;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Notifications;

public sealed record NotificationDto(Guid Id, string Kind, string Section, string Title, string? Body,
    Guid? TargetId, DateTimeOffset CreatedAt, bool Unread);

public sealed record NotificationFeed(IReadOnlyList<NotificationDto> Items, int Unread);

/// <summary>Creates the notification rows. Called from the handlers that own each event.</summary>
public static class Notifier
{
    /// <summary>Everyone active except the person who caused it.</summary>
    public static async Task FanOutAsync(IAppDbContext db, IClock clock, NotificationKind kind, string section,
        string title, string? body, Guid? targetId, Guid? exceptMemberId, CancellationToken ct)
    {
        var recipients = await db.Members
            .Where(m => m.Status == Domain.Members.MemberStatus.Active)
            .Select(m => m.Id)
            .ToListAsync(ct);

        var now = clock.UtcNow;
        foreach (var recipient in recipients)
        {
            if (exceptMemberId is not null && recipient == exceptMemberId.Value) continue;
            db.Notifications.Add(Notification.Create(recipient, kind, section, title, body, targetId, now));
        }

        await db.SaveChangesAsync(ct);
    }

    public static async Task ToAdminsAsync(IAppDbContext db, IClock clock, NotificationKind kind, string section,
        string title, string? body, Guid? targetId, CancellationToken ct)
    {
        var admins = await db.Members.Where(m => m.Role == Domain.Members.MemberRole.Admin).Select(m => m.Id).ToListAsync(ct);
        var now = clock.UtcNow;
        foreach (var admin in admins)
            db.Notifications.Add(Notification.Create(admin, kind, section, title, body, targetId, now));
        await db.SaveChangesAsync(ct);
    }

    public static void ToOne(IAppDbContext db, IClock clock, Guid memberId, NotificationKind kind, string section,
        string title, string? body, Guid? targetId)
    {
        db.Notifications.Add(Notification.Create(memberId, kind, section, title, body, targetId, clock.UtcNow));
    }
}

public sealed class NotificationReader(IAppDbContext db, IClock clock)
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

public sealed class MarkNotificationsSeenHandler(IAppDbContext db, IClock clock)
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
