using Dafter.Application.Admin.Interfaces;
using Dafter.Application.Common;
using Dafter.Domain.Common;
using Dafter.Domain.Members;

namespace Dafter.Application.Admin;

/// <summary>
/// Taking a request off the list. A member who wrote nothing is deleted with their session rows; a
/// member who has content is only stopped, because their posts must keep their author.
/// </summary>
public sealed class RemoveMemberHandler(IUnitOfWork unitOfWork) : IRemoveMemberHandler
{
    public async Task<Result<RemovalResult>> HandleAsync(Guid memberId, CancellationToken ct)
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
}
