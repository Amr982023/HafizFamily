using System.Text.Json;
using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Application.Tree.Interfaces;
using Dafter.Domain.Common;
using Dafter.Domain.Tree;

namespace Dafter.Application.Tree;

/// <summary>
/// The whole tree in one service: the pages it shows, the people added and edited, the suggestions
/// members send for the admin to review, and the bulk import that matches by id or by name.
/// </summary>
public sealed class TreeService(IUnitOfWork unitOfWork, IClock clock) : ITreeService
{
    public async Task<IReadOnlyList<PersonDto>> AllAsync(CancellationToken ct) =>
        (await unitOfWork.Tree.AllAsync(ct)).Select(ToDto).ToList();

    public async Task<PersonPageDto?> PersonAsync(Guid id, CancellationToken ct)
    {
        var person = await unitOfWork.Tree.FindAsync(id, ct);
        if (person is null) return null;

        var me = ToDto(person);
        var children = (await unitOfWork.Tree.ChildrenAsync(id, ct)).Select(ToDto).ToList();

        var siblings = person.ParentPersonId is null
            ? []
            : (await unitOfWork.Tree.SiblingsAsync(person.ParentPersonId.Value, id, ct)).Select(ToDto).ToList();

        var photos = person.MemberId is null ? 0 : await unitOfWork.Tree.PhotoCountForMemberAsync(person.MemberId.Value, ct);

        return new PersonPageDto(me, children, siblings, photos, 0);
    }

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

    public async Task<IReadOnlyList<SuggestionRow>> PendingAsync(CancellationToken ct) =>
        await unitOfWork.Tree.PendingAsync(ct);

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

    public Task<TreeImportOutcome> ImportAsync(TreeImportRequest request, CancellationToken ct) =>
        TreeImport.RunAsync(unitOfWork, request, ct);

    private static PersonDto ToDto(Person p) =>
        new(p.Id, p.FullName, p.MemberId, p.ParentPersonId, p.BirthYear, p.DeathYear, p.Relation, p.City, p.Note,
            p.PhotoImageId, p.SpouseName, p.Gender);
}
