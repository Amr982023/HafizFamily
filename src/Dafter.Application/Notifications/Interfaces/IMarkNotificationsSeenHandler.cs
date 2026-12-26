using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Notifications;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Notifications.Interfaces;

public interface IMarkNotificationsSeenHandler
{
    Task<Result<int>> HandleAsync(Guid memberId, CancellationToken ct);
}
