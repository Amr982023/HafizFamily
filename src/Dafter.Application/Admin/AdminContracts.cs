using Dafter.Application.Abstractions;
using Dafter.Application.Auth;
using Dafter.Application.Common;
using Dafter.Domain;
using Dafter.Domain.Members;
using Dafter.Domain.Notifications;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Admin;

public sealed record PendingMemberDto(Guid Id, string FullName, string Email, DateTimeOffset CreatedAt, bool EmailVerified);

public sealed record ActiveMemberDto(Guid Id, string FullName, string Email, string Role, DateTimeOffset CreatedAt,
    DateTimeOffset? ActivatedAt);

/// <summary>Whether the request was deleted outright or only stopped.</summary>
public sealed record RemovalResult(bool Removed, bool Deactivated);
