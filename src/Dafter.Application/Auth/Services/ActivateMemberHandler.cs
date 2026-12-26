using Dafter.Application.Abstractions;
using Dafter.Application.Auth.Interfaces;
using Dafter.Application.Common;
using Dafter.Domain;
using Dafter.Domain.Common;
using Dafter.Domain.Members;

namespace Dafter.Application.Auth;

public sealed class ActivateMemberHandler(IUnitOfWork unitOfWork, IClock clock, ICacheService cache) : IActivateMemberHandler
{
    public async Task<Result<MemberProfile>> HandleAsync(Guid memberId, Guid actorId, CancellationToken ct)
    {
        var member = await unitOfWork.Members.FindAsync(memberId, ct);
        if (member is null) return Result<MemberProfile>.Fail("member.not_found", "No such member.");

        try
        {
            member.Activate(actorId, clock.UtcNow);
        }
        catch (DomainException ex)
        {
            return Result<MemberProfile>.Fail(ex.Code, ex.Message);
        }

        // The bell entry that said «مستني تفعيل» is done with, now that they are in.
        unitOfWork.Members.ClearPendingNotifications(member.Id);
        unitOfWork.Members.Update(member);
        await unitOfWork.SaveChangesAsync(ct);

        await cache.RemoveAsync(CacheKeys.MemberProfile(member.Id), ct);
        return Result<MemberProfile>.Ok(AuthRules.ToProfile(member));
    }
}
