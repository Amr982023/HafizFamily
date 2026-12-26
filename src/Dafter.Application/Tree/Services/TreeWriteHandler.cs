using System.Text.Json;
using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Application.Tree.Interfaces;
using Dafter.Domain.Common;
using Dafter.Domain.Tree;

namespace Dafter.Application.Tree;

public sealed class TreeWriteHandler(IUnitOfWork unitOfWork, IClock clock) : ITreeWriteHandler
{
    public async Task<Result<Guid>> AddAsync(string fullName, Guid? parentPersonId, Guid? memberId, int? birthYear,
        string? relation, string? city, string? spouseName, PersonGender? gender, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(fullName)) return Result<Guid>.Fail("person.name_required", "الاسم مطلوب.");
        if (parentPersonId is not null && !await unitOfWork.Tree.AnyAsync(p => p.Id == parentPersonId, ct))
            return Result<Guid>.Fail("person.parent_missing", "الأب/الأم في الشجرة مش موجود.");

        var person = new Person(Guid.NewGuid(), fullName, memberId, parentPersonId, birthYear, relation);
        person.Update(relation, city, null, null, null, spouseName, gender);
        await unitOfWork.Tree.AddPersonAsync(person, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return Result<Guid>.Ok(person.Id);
    }

    /// <summary>A save carries only what it changed; the rest of the person is left alone.</summary>
    public async Task<Result<bool>> UpdateAsync(Guid id, PersonEdit edit, CancellationToken ct)
    {
        var person = await unitOfWork.Tree.FindAsync(id, ct);
        if (person is null) return Result<bool>.Fail("person.not_found", "الشخص مش موجود.");
        person.Apply(edit);
        unitOfWork.Tree.Update(person);
        await unitOfWork.SaveChangesAsync(ct);
        return Result<bool>.Ok(true);
    }

    public async Task<Result<Guid>> SuggestAsync(Guid memberId, Guid? personId, object payload, CancellationToken ct)
    {
        var suggestion = new TreeSuggestion
        {
            Id = Guid.NewGuid(), MemberId = memberId, PersonId = personId,
            Payload = JsonSerializer.Serialize(payload), CreatedAt = clock.UtcNow
        };
        await unitOfWork.Tree.AddSuggestionAsync(suggestion, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return Result<Guid>.Ok(suggestion.Id);
    }

    public async Task<IReadOnlyList<object>> PendingAsync(CancellationToken ct) =>
        (await unitOfWork.Tree.PendingAsync(ct)).Cast<object>().ToList();

    public async Task<Result<bool>> ReviewAsync(Guid actorId, Guid suggestionId, bool accept, CancellationToken ct)
    {
        var suggestion = await unitOfWork.Tree.FindSuggestionAsync(suggestionId, ct);
        if (suggestion is null) return Result<bool>.Fail("suggestion.not_found", "الاقتراح مش موجود.");
        suggestion.ReviewedAt = clock.UtcNow;
        suggestion.ReviewedBy = actorId;
        suggestion.Accepted = accept;
        await unitOfWork.SaveChangesAsync(ct);
        return Result<bool>.Ok(true);
    }
}
