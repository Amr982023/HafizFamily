using Dafter.Application.Abstractions;
using Dafter.Application.Admin.Interfaces;
using Dafter.Application.Auth;
using Dafter.Application.Common;
using Dafter.Domain;
using Dafter.Domain.Common;
using Dafter.Domain.Members;

namespace Dafter.Application.Admin;

/// <summary>
/// The admin's one door: the two member lists, letting someone in, stopping someone, and taking a
/// request off the list — with the rule that the admin account itself is never touched.
/// </summary>
public sealed class AdminService(IUnitOfWork unitOfWork, IClock clock, ICacheService cache) : IAdminService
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

    /// <summary>
    /// Taking a request off the list. A member who wrote nothing is deleted with their session rows; a
    /// member who has content is only stopped, because their posts must keep their author.
    /// </summary>
    public async Task<Result<RemovalResult>> RemoveAsync(Guid memberId, CancellationToken ct)
    {
        var member = await unitOfWork.Members.FindAsync(memberId, ct);
        if (member is null) return Result<RemovalResult>.Fail("member.not_found", "مفيش عضو بالرقم ده.");
        if (member.Role == MemberRole.Admin)
            return Result<RemovalResult>.Fail("member.admin_immutable", "حساب الأدمن مش بيتشال.");

        // The bell entry that said «مستني تفعيل» has no meaning once they are handled.
        unitOfWork.Members.ClearPendingNotifications(memberId);

        if (await unitOfWork.Members.HasWrittenAnythingAsync(memberId, ct))
        {
            member.Deactivate();
            unitOfWork.Members.Update(member);
            await unitOfWork.SaveChangesAsync(ct);
            return Result<RemovalResult>.Ok(new RemovalResult(false, true));
        }

        // Nothing of theirs to keep. Sessions and notifications are not content, so they go with them.
        unitOfWork.Members.RemoveSessions(memberId);
        unitOfWork.Members.Remove(member);
        await unitOfWork.SaveChangesAsync(ct);
        return Result<RemovalResult>.Ok(new RemovalResult(true, false));
    }

    /// <summary>Stopping an active member. The admin account cannot be stopped, and the domain says so.</summary>
    public async Task<Result<bool>> DeactivateAsync(Guid memberId, CancellationToken ct)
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

    public async Task<Result<MemberProfile>> ActivateAsync(Guid memberId, Guid actorId, CancellationToken ct)
    {
        var member = await unitOfWork.Members.FindAsync(memberId, ct);
        if (member is null) return Result<MemberProfile>.Fail("member.not_found", "مفيش عضو بالرقم ده.");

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
