using Dafter.Application.Auth;
using Dafter.Application.Common;
using Dafter.Domain.Common;

namespace Dafter.Application.Admin.Interfaces;

/// <summary>What the admin dashboard reads: who is waiting at the door, and who is already in.</summary>
public interface IAdminService
{
    Task<IReadOnlyList<PendingMemberDto>> PendingAsync(CancellationToken ct);

    Task<IReadOnlyList<ActiveMemberDto>> ActiveAsync(CancellationToken ct);

    Task<Result<RemovalResult>> RemoveAsync(Guid memberId, CancellationToken ct);

    Task<Result<bool>> DeactivateAsync(Guid memberId, CancellationToken ct);

    Task<Result<MemberProfile>> ActivateAsync(Guid memberId, Guid actorId, CancellationToken ct);
}
