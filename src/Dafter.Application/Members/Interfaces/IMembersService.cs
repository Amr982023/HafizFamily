using Dafter.Application.Common;
using Dafter.Application.Engagement.Interfaces;
using Dafter.Domain.Members;
using Dafter.Domain.Common;

namespace Dafter.Application.Members.Interfaces;

/// <summary>What a profile save carries: the fields it means to change, and nothing else.</summary>
public sealed record ProfilePatch(
    ProfileEdit Edit,
    bool HasPhone, string? Phone,
    bool? NumbersOptIn,
    bool? MapOptIn);

public sealed record ProfileDto(Guid Id, string FullName, string? Branch, string? Relation, DateOnly? BirthDate,
    string? City, string? Phone, bool NumbersOptIn, bool MapOptIn);

/// <summary>What a member can change about themselves, and the list the pickers read.</summary>
public interface IMembersService
{
    Task<IReadOnlyList<MemberChoice>> ChoicesAsync(CancellationToken ct);

    Task<Result<DateOnly>> SetBirthdayAsync(Guid memberId, DateOnly? birthDate, CancellationToken ct);

    Task<ProfileDto?> UpdateProfileAsync(Guid memberId, ProfilePatch patch, CancellationToken ct);
}
