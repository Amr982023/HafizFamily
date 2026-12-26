using Dafter.Application.Abstractions;
using Dafter.Application.Auth;
using Dafter.Application.Common;
using Dafter.Domain;
using Dafter.Domain.Members;
using Dafter.Domain.Notifications;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Admin.Interfaces;

public interface IRemoveMemberHandler
{
    Task<Result<RemovalResult>> HandleAsync(Guid memberId, CancellationToken ct);
}
