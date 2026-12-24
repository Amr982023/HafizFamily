using System.Text.Json;
using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Tree;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Tree;

public sealed record PersonDto(Guid Id, string FullName, Guid? MemberId, Guid? ParentPersonId,
    int? BirthYear, int? DeathYear, string? Relation, string? City, string? Note);

public sealed record PersonPageDto(PersonDto Person, IReadOnlyList<PersonDto> Children,
    IReadOnlyList<PersonDto> Siblings, int PhotoCount, int MemoryCount);

public sealed class TreeReader(IAppDbContext db)
{
    public async Task<IReadOnlyList<PersonDto>> AllAsync(CancellationToken ct) =>
        await db.People.OrderBy(p => p.BirthYear).Select(p => new PersonDto(p.Id, p.FullName, p.MemberId,
            p.ParentPersonId, p.BirthYear, p.DeathYear, p.Relation, p.City, p.Note)).ToListAsync(ct);

    public async Task<PersonPageDto?> PersonAsync(Guid id, CancellationToken ct)
    {
        var person = await db.People.FirstOrDefaultAsync(p => p.Id == id, ct);
        if (person is null) return null;

        var children = await db.People.Where(p => p.ParentPersonId == id)
            .Select(p => new PersonDto(p.Id, p.FullName, p.MemberId, p.ParentPersonId, p.BirthYear, p.DeathYear, p.Relation, p.City, p.Note))
            .ToListAsync(ct);

        var siblings = person.ParentPersonId is null
            ? []
            : await db.People.Where(p => p.ParentPersonId == person.ParentPersonId && p.Id != id)
                .Select(p => new PersonDto(p.Id, p.FullName, p.MemberId, p.ParentPersonId, p.BirthYear, p.DeathYear, p.Relation, p.City, p.Note))
                .ToListAsync(ct);

        var photos = person.MemberId is null ? 0 :
            await db.PostImages.CountAsync(i => db.Posts.Any(p => p.Id == i.PostId && p.AuthorId == person.MemberId), ct);

        return new PersonPageDto(
            new PersonDto(person.Id, person.FullName, person.MemberId, person.ParentPersonId, person.BirthYear, person.DeathYear, person.Relation, person.City, person.Note),
            children, siblings, photos, 0);
    }
}

public sealed class TreeWriteHandler(IAppDbContext db, IClock clock)
{
    public async Task<Result<Guid>> AddAsync(string fullName, Guid? parentPersonId, Guid? memberId, int? birthYear, string? relation, string? city, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(fullName)) return Result<Guid>.Fail("person.name_required", "الاسم مطلوب.");
        if (parentPersonId is not null && !await db.People.AnyAsync(p => p.Id == parentPersonId, ct))
            return Result<Guid>.Fail("person.parent_missing", "الأب/الأم في الشجرة مش موجود.");

        var person = new Person(Guid.NewGuid(), fullName, memberId, parentPersonId, birthYear, relation);
        person.Update(relation, city, null, null);
        db.People.Add(person);
        await db.SaveChangesAsync(ct);
        return Result<Guid>.Ok(person.Id);
    }

    public async Task<Result<bool>> UpdateAsync(Guid id, string? relation, string? city, string? note, int? deathYear, CancellationToken ct)
    {
        var person = await db.People.FirstOrDefaultAsync(p => p.Id == id, ct);
        if (person is null) return Result<bool>.Fail("person.not_found", "الشخص مش موجود.");
        person.Update(relation, city, note, deathYear);
        await db.SaveChangesAsync(ct);
        return Result<bool>.Ok(true);
    }

    public async Task<Result<Guid>> SuggestAsync(Guid memberId, Guid? personId, object payload, CancellationToken ct)
    {
        var suggestion = new TreeSuggestion
        {
            Id = Guid.NewGuid(), MemberId = memberId, PersonId = personId,
            Payload = JsonSerializer.Serialize(payload), CreatedAt = clock.UtcNow
        };
        db.TreeSuggestions.Add(suggestion);
        await db.SaveChangesAsync(ct);
        return Result<Guid>.Ok(suggestion.Id);
    }

    public async Task<IReadOnlyList<object>> PendingAsync(CancellationToken ct) =>
        await db.TreeSuggestions.Where(s => s.ReviewedAt == null).OrderBy(s => s.CreatedAt)
            .Select(s => (object)new { s.Id, s.MemberId, s.PersonId, s.Payload, s.CreatedAt })
            .ToListAsync(ct);

    public async Task<Result<bool>> ReviewAsync(Guid actorId, Guid suggestionId, bool accept, CancellationToken ct)
    {
        var suggestion = await db.TreeSuggestions.FirstOrDefaultAsync(s => s.Id == suggestionId, ct);
        if (suggestion is null) return Result<bool>.Fail("suggestion.not_found", "الاقتراح مش موجود.");
        suggestion.ReviewedAt = clock.UtcNow;
        suggestion.ReviewedBy = actorId;
        suggestion.Accepted = accept;
        await db.SaveChangesAsync(ct);
        return Result<bool>.Ok(true);
    }
}
