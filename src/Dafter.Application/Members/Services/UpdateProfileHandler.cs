using Dafter.Application.Members.Interfaces;
using Dafter.Domain.Common;

namespace Dafter.Application.Members;

/// <summary>
/// A save carries only the fields it means to change: the patch says which ones arrived, so
/// showing your number cannot blank your birthday, and a birthday cannot blank your city.
/// </summary>
public sealed class UpdateProfileHandler(IUnitOfWork unitOfWork) : IUpdateProfileHandler
{
    public async Task<ProfileDto?> HandleAsync(Guid memberId, ProfilePatch patch, CancellationToken ct)
    {
        var member = await unitOfWork.Members.FindAsync(memberId, ct);
        if (member is null) return null;

        member.Apply(patch.Edit);
        if (patch.HasPhone) member.SetPhone(patch.Phone);
        if (patch.NumbersOptIn is { } numbers) member.SetNumbersOptIn(numbers);
        if (patch.MapOptIn is { } map) member.SetMapOptIn(map);

        unitOfWork.Members.Update(member);
        await unitOfWork.SaveChangesAsync(ct);

        return new ProfileDto(member.Id, member.FullName, member.Branch, member.Relation, member.BirthDate,
            member.City, member.Phone, member.NumbersOptIn, member.MapOptIn);
    }
}
