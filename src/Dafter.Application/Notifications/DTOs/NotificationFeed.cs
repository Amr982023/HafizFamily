using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Notifications;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Notifications;

public sealed record NotificationFeed(IReadOnlyList<NotificationDto> Items, int Unread);
