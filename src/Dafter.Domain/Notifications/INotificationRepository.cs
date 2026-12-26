namespace Dafter.Domain.Notifications;

public interface INotificationRepository : Common.IRepository<Notification>
{
    /// <summary>Everyone active except the person who caused it.</summary>
    Task<IReadOnlyList<Guid>> ActiveMemberIdsAsync(Guid? exceptMemberId, CancellationToken ct);

    Task<IReadOnlyList<Guid>> AdminMemberIdsAsync(CancellationToken ct);

    Task<IReadOnlyList<NotificationRow>> FeedAsync(Guid memberId, DateTimeOffset? seenAt, int take, CancellationToken ct);

    Task<int> UnreadCountAsync(Guid memberId, DateTimeOffset? seenAt, CancellationToken ct);
}

/// <summary>One notification as the bell lists it, with whether it arrived after the member last looked.</summary>
public sealed record NotificationRow(Guid Id, NotificationKind Kind, string Section, string Title, string? Body,
    Guid? TargetId, DateTimeOffset CreatedAt, bool Unread);
