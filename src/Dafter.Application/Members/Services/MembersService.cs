using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Application.Engagement.Interfaces;
using Dafter.Application.Members.Interfaces;
using Dafter.Domain.Common;

namespace Dafter.Application.Members;

public sealed class MembersService(IUnitOfWork unitOfWork, IClock clock) : IMembersService
{
    public async Task<IReadOnlyList<MemberChoice>> ChoicesAsync(CancellationToken ct)
    {
        var inside = await unitOfWork.Members.ListInsideAsync(ct);
        return inside
            .OrderBy(m => m.FullName)
            .Select(m => new MemberChoice(m.Id, m.FullName, m.BirthDate))
            .ToList();
    }

    /// <summary>
    /// The calendar's «ضيف عيد ميلاد» shortcut. A birthday is one date on the member, the same field the
    /// profile page writes, so this never creates an event: the upcoming-birthdays list already reads it
    /// from the member and counts how many years they are turning.
    /// </summary>
    public async Task<Result<DateOnly>> SetBirthdayAsync(Guid memberId, DateOnly? birthDate, CancellationToken ct)
    {
        var member = await unitOfWork.Members.FindAsync(memberId, ct);
        if (member is null) return Result<DateOnly>.Fail("member.not_found", "مفيش عضو بالرقم ده.");
        if (birthDate is null) return Result<DateOnly>.Fail("birthday.required", "اختار التاريخ الأول.");

        var date = birthDate.Value;
        var today = DateOnly.FromDateTime(clock.UtcNow.UtcDateTime);
        if (date.Year < 1900 || date > today) return Result<DateOnly>.Fail("birthday.bad_date", "التاريخ ده مش مظبوط.");

        member.SetBirthDate(date);
        unitOfWork.Members.Update(member);
        await unitOfWork.SaveChangesAsync(ct);
        return Result<DateOnly>.Ok(date);
    }

    /// <summary>
    /// A save carries only the fields it means to change: the patch says which ones arrived, so
    /// showing your number cannot blank your birthday, and a birthday cannot blank your city.
    /// </summary>
    public async Task<ProfileDto?> UpdateProfileAsync(Guid memberId, ProfilePatch patch, CancellationToken ct)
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
