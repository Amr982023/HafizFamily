using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Notifications;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Notifications;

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
