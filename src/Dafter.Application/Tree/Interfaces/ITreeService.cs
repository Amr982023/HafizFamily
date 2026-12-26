using Dafter.Application.Common;
using Dafter.Domain.Common;
using Dafter.Domain.Tree;

namespace Dafter.Application.Tree.Interfaces;

/// <summary>The family tree: reading it, adding and editing a person, the suggestions members send, and the bulk import.</summary>
public interface ITreeService
{
    Task<IReadOnlyList<PersonDto>> AllAsync(CancellationToken ct);

    Task<PersonPageDto?> PersonAsync(Guid id, CancellationToken ct);

    Task<Result<Guid>> AddAsync(string fullName, Guid? parentPersonId, Guid? memberId, int? birthYear,
        string? relation, string? city, string? spouseName, PersonGender? gender, CancellationToken ct);

    Task<Result<bool>> UpdateAsync(Guid id, PersonEdit edit, CancellationToken ct);

    Task<Result<Guid>> SuggestAsync(Guid memberId, Guid? personId, object payload, CancellationToken ct);

    Task<IReadOnlyList<SuggestionRow>> PendingAsync(CancellationToken ct);

    Task<Result<bool>> ReviewAsync(Guid actorId, Guid suggestionId, bool accept, CancellationToken ct);

    Task<TreeImportOutcome> ImportAsync(TreeImportRequest request, CancellationToken ct);
}
