using Dafter.Application.Admin.Interfaces;
using Dafter.Domain.Common;
using Dafter.Domain.Members;

namespace Dafter.Application.Admin;

/// <summary>What the admin dashboard reads: who is waiting at the door, and who is already in.</summary>
public sealed class AdminMembersReader(IUnitOfWork unitOfWork) : IAdminMembersReader
{
    /// <summary>Waiting means never let in. Someone who was activated and later stopped is not a request.</summary>
    public async Task<IReadOnlyList<PendingMemberDto>> PendingAsync(CancellationToken ct)
    {
        var waiting = await unitOfWork.Members.ListWaitingAsync(ct);
        return waiting
            .Select(m => new PendingMemberDto(m.Id, m.FullName, m.Email, m.CreatedAt, m.EmailVerifiedAt != null))
            .ToList();
    }

    public async Task<IReadOnlyList<ActiveMemberDto>> ActiveAsync(CancellationToken ct)
    {
        var inside = await unitOfWork.Members.ListInsideAsync(ct);
        return inside
            .Select(m => new ActiveMemberDto(m.Id, m.FullName, m.Email,
                m.Role == MemberRole.Admin ? "Admin" : "Member", m.CreatedAt, m.ActivatedAt))
            .ToList();
    }
}
