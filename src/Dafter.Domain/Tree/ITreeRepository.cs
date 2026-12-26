namespace Dafter.Domain.Tree;

/// <summary>A suggestion as the admin list shows it, before it is accepted or refused.</summary>
public sealed record SuggestionRow(Guid Id, Guid MemberId, Guid? PersonId, string Payload, DateTimeOffset CreatedAt);

/// <summary>The tree's reads and writes, kept behind one door like every other section.</summary>
public interface ITreeRepository : Common.IRepository<Person>
{
    Task<IReadOnlyList<Person>> AllAsync(CancellationToken ct);

    

    Task<IReadOnlyList<Person>> ChildrenAsync(Guid parentId, CancellationToken ct);

    Task<IReadOnlyList<Person>> SiblingsAsync(Guid parentId, Guid exceptId, CancellationToken ct);

    Task<int> PhotoCountForMemberAsync(Guid memberId, CancellationToken ct);

    Task<IReadOnlyList<Person>> AllTrackedAsync(CancellationToken ct);

    Task<IReadOnlyList<Guid>> ExistingMemberIdsAsync(IReadOnlyList<Guid> memberIds, CancellationToken ct);

    Task AddPersonAsync(Person person, CancellationToken ct);

    Task AddSuggestionAsync(TreeSuggestion suggestion, CancellationToken ct);

    Task<TreeSuggestion?> FindSuggestionAsync(Guid suggestionId, CancellationToken ct);

    Task<IReadOnlyList<SuggestionRow>> PendingAsync(CancellationToken ct);
}
