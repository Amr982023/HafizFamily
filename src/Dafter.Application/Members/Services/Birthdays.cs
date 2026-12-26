using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Application.Members.Interfaces;
using Dafter.Domain.Common;

namespace Dafter.Application.Members;

/// <summary>
/// The calendar's «ضيف عيد ميلاد» shortcut. A birthday is one date on the member, the same field the
/// profile page writes, so this never creates an event: the upcoming-birthdays list already reads it
/// from the member and counts how many years they are turning.
/// </summary>
public sealed class SetBirthdayHandler(IUnitOfWork unitOfWork, IClock clock) : ISetBirthdayHandler
{
    public async Task<Result<DateOnly>> HandleAsync(Guid memberId, DateOnly? birthDate, CancellationToken ct)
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
}
