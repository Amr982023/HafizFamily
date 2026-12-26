using Dafter.Application.Abstractions;
using Dafter.Application.Auth;
using Dafter.Application.Common;
using Dafter.Domain;
using Dafter.Domain.Members;
using Dafter.Domain.Notifications;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Admin.Interfaces;

public interface IAdminMembersReader
{
    Task<IReadOnlyList<PendingMemberDto>> PendingAsync(CancellationToken ct);
    Task<IReadOnlyList<ActiveMemberDto>> ActiveAsync(CancellationToken ct);
}
