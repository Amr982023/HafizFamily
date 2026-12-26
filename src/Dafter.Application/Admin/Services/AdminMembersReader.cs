using Dafter.Application.Abstractions;
using Dafter.Application.Auth;
using Dafter.Application.Common;
using Dafter.Domain;
using Dafter.Domain.Members;
using Dafter.Domain.Notifications;
using Microsoft.EntityFrameworkCore;

using Dafter.Application.Admin.Interfaces;

namespace Dafter.Application.Admin;

/// <summary>What the admin dashboard reads: who is waiting at the door, and who is already in.</summary>
public sealed class AdminMembersReader(IAppDbContext db) : IAdminMembersReader
{
    /// <summary>Waiting means never let in. Someone who was activated and later stopped is not a request.</summary>
    public async Task<IReadOnlyList<PendingMemberDto>> PendingAsync(CancellationToken ct) =>
        await db.Members.Where(m => m.Status == MemberStatus.Inactive && m.ActivatedAt == null)
            .OrderBy(m => m.CreatedAt)
            .Select(m => new PendingMemberDto(m.Id, m.FullName, m.Email, m.CreatedAt, m.EmailVerifiedAt != null))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<ActiveMemberDto>> ActiveAsync(CancellationToken ct) =>
        await db.Members.Where(m => m.Status == MemberStatus.Active)
            .OrderBy(m => m.ActivatedAt ?? m.CreatedAt)
            .Select(m => new ActiveMemberDto(m.Id, m.FullName, m.Email,
                m.Role == MemberRole.Admin ? "Admin" : "Member", m.CreatedAt, m.ActivatedAt))
            .ToListAsync(ct);
}
