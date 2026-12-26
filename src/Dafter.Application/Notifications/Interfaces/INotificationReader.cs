using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Notifications;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Notifications.Interfaces;

public interface INotificationReader
{
    Task<NotificationFeed> FeedAsync(Guid memberId, int take, CancellationToken ct);
}
