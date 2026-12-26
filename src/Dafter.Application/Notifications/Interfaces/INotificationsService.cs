using Dafter.Application.Common;

namespace Dafter.Application.Notifications.Interfaces;

/// <summary>The bell: what arrived for a member, and the marker that says they looked.</summary>
public interface INotificationsService
{
    Task<NotificationFeed> FeedAsync(Guid memberId, int take, CancellationToken ct);

    Task<Result<int>> MarkSeenAsync(Guid memberId, CancellationToken ct);
}
