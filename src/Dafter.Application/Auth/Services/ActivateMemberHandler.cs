using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain;
using Dafter.Domain.Auth;
using Dafter.Domain.Members;
using Microsoft.EntityFrameworkCore;

using Dafter.Application.Auth.Interfaces;

namespace Dafter.Application.Auth;

public sealed class ActivateMemberHandler(IAppDbContext db, IClock clock, ICacheService cache) : IActivateMemberHandler
{
    public async Task<Result<MemberProfile>> HandleAsync(Guid memberId, Guid actorId, CancellationToken ct)
    {
        var member = await db.Members.FirstOrDefaultAsync(m => m.Id == memberId, ct);
        if (member is null) return Result<MemberProfile>.Fail("member.not_found", "No such member.");

        try
        {
            member.Activate(actorId, clock.UtcNow);
        }
        catch (DomainException ex)
        {
            return Result<MemberProfile>.Fail(ex.Code, ex.Message);
        }

        await db.SaveChangesAsync(ct);

        // The bell entry that said «مستني تفعيل» is done with, now that they are in.
        await Dafter.Application.Admin.RemoveMemberHandler.ClearPendingNotificationsAsync(db, member.Id, ct);
        await db.SaveChangesAsync(ct);

        await cache.RemoveAsync(CacheKeys.MemberProfile(member.Id), ct);
        return Result<MemberProfile>.Ok(AuthRules.ToProfile(member));
    }
}
