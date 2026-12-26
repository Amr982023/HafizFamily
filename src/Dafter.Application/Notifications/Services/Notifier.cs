using Dafter.Application.Abstractions;
using Dafter.Domain.Common;
using Dafter.Domain.Notifications;

namespace Dafter.Application.Notifications;

/// <summary>Creates the notification rows. Called from the handlers that own each event.</summary>
public static class Notifier
{
    /// <summary>Everyone active except the person who caused it.</summary>
    public static async Task FanOutAsync(IUnitOfWork unitOfWork, IClock clock, NotificationKind kind, string section,
        string title, string? body, Guid? targetId, Guid? exceptMemberId, CancellationToken ct)
    {
        var recipients = await unitOfWork.Notifications.ActiveMemberIdsAsync(exceptMemberId, ct);
        var now = clock.UtcNow;
        foreach (var recipient in recipients)
            await unitOfWork.Notifications.AddAsync(Notification.Create(recipient, kind, section, title, body, targetId, now), ct);

        await unitOfWork.SaveChangesAsync(ct);
    }

    public static async Task ToAdminsAsync(IUnitOfWork unitOfWork, IClock clock, NotificationKind kind, string section,
        string title, string? body, Guid? targetId, CancellationToken ct)
    {
        var admins = await unitOfWork.Notifications.AdminMemberIdsAsync(ct);
        var now = clock.UtcNow;
        foreach (var admin in admins)
            await unitOfWork.Notifications.AddAsync(Notification.Create(admin, kind, section, title, body, targetId, now), ct);

        await unitOfWork.SaveChangesAsync(ct);
    }

    public static async Task ToOneAsync(IUnitOfWork unitOfWork, IClock clock, Guid memberId, NotificationKind kind, string section,
        string title, string? body, Guid? targetId, CancellationToken ct)
    {
        await unitOfWork.Notifications.AddAsync(
            Notification.Create(memberId, kind, section, title, body, targetId, clock.UtcNow), ct);
    }
}
