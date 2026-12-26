using Dafter.Domain.Members;

namespace Dafter.Application.Members.Interfaces;

/// <summary>What a profile save carries: the fields it means to change, and nothing else.</summary>
public sealed record ProfilePatch(
    ProfileEdit Edit,
    bool HasPhone, string? Phone,
    bool? NumbersOptIn,
    bool? MapOptIn);

public sealed record ProfileDto(Guid Id, string FullName, string? Branch, string? Relation, DateOnly? BirthDate,
    string? City, string? Phone, bool NumbersOptIn, bool MapOptIn);

public interface IUpdateProfileHandler
{
    Task<ProfileDto?> HandleAsync(Guid memberId, ProfilePatch patch, CancellationToken ct);
}
