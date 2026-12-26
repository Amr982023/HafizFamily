namespace Dafter.Domain.Directory;

/// <summary>One recommendation as the directory lists it, with the member who vouched for it.</summary>
public sealed record TrustRow(Guid Id, TrustCategory Category, string Name, string? Area, string? Phone, string? Note,
    string UsedByName, DateTimeOffset CreatedAt);

public sealed record NumberRow(Guid MemberId, string FullName, string? Phone, string? Branch, bool OptedIn);

public sealed record MapPinRow(Guid MemberId, string FullName, string City, string? Branch);

public interface IDirectoryRepository : Common.IRepository<TrustEntry>
{
    Task<IReadOnlyList<TrustRow>> TrustAsync(TrustCategory? category, CancellationToken ct);

    Task<IReadOnlyList<NumberRow>> NumbersAsync(Guid viewerId, bool isAdmin, Guid? memberId, CancellationToken ct);

    Task<IReadOnlyList<MapPinRow>> MapAsync(CancellationToken ct);
}
