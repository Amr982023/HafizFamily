using Dafter.Application.Abstractions;
using Dafter.Application.Auth;
using Dafter.Application.Common;
using Dafter.Domain;
using Dafter.Domain.Members;
using Dafter.Domain.Notifications;
using Microsoft.EntityFrameworkCore;

using Dafter.Application.Admin.Interfaces;

namespace Dafter.Application.Admin;

/// <summary>Stopping an active member. The admin account cannot be stopped, and the domain says so.</summary>
public sealed class DeactivateMemberHandler(IAppDbContext db, ICacheService cache) : IDeactivateMemberHandler
{
    public async Task<Result<bool>> HandleAsync(Guid memberId, CancellationToken ct)
    {
        var member = await db.Members.FirstOrDefaultAsync(m => m.Id == memberId, ct);
        if (member is null) return Result<bool>.Fail("member.not_found", "مفيش عضو بالرقم ده.");

        try
        {
            member.Deactivate();
        }
        catch (DomainException ex)
        {
            return Result<bool>.Fail(ex.Code, ex.Message);
        }

        await RemoveMemberHandler.ClearPendingNotificationsAsync(db, memberId, ct);
        await db.SaveChangesAsync(ct);
        await cache.RemoveAsync(CacheKeys.MemberProfile(member.Id), ct);
        return Result<bool>.Ok(true);
    }
}
