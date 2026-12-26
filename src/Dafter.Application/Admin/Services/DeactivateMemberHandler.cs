using Dafter.Application.Abstractions;
using Dafter.Application.Admin.Interfaces;
using Dafter.Application.Auth;
using Dafter.Application.Common;
using Dafter.Domain;
using Dafter.Domain.Common;
using Dafter.Domain.Members;

namespace Dafter.Application.Admin;

/// <summary>Stopping an active member. The admin account cannot be stopped, and the domain says so.</summary>
public sealed class DeactivateMemberHandler(IUnitOfWork unitOfWork, ICacheService cache) : IDeactivateMemberHandler
{
    public async Task<Result<bool>> HandleAsync(Guid memberId, CancellationToken ct)
    {
        var member = await unitOfWork.Members.FindAsync(memberId, ct);
        if (member is null) return Result<bool>.Fail("member.not_found", "مفيش عضو بالرقم ده.");

        try
        {
            member.Deactivate();
        }
        catch (DomainException ex)
        {
            return Result<bool>.Fail(ex.Code, ex.Message);
        }

        unitOfWork.Members.ClearPendingNotifications(memberId);
        unitOfWork.Members.Update(member);
        await unitOfWork.SaveChangesAsync(ct);
        await cache.RemoveAsync(CacheKeys.MemberProfile(member.Id), ct);
        return Result<bool>.Ok(true);
    }
}
