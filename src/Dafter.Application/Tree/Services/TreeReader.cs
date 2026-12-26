using System.Linq.Expressions;
using System.Text.Json;
using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Tree;
using Microsoft.EntityFrameworkCore;

using Dafter.Application.Tree.Interfaces;

namespace Dafter.Application.Tree;

public sealed class TreeReader(IAppDbContext db) : ITreeReader
{
    private static readonly Expression<Func<Person, PersonDto>> Projection = p => new PersonDto(
        p.Id, p.FullName, p.MemberId, p.ParentPersonId, p.BirthYear, p.DeathYear, p.Relation, p.City, p.Note,
        p.PhotoImageId, p.SpouseName, p.Gender);

    public async Task<IReadOnlyList<PersonDto>> AllAsync(CancellationToken ct) =>
        await db.People.OrderBy(p => p.BirthYear).Select(Projection).ToListAsync(ct);

    public async Task<PersonPageDto?> PersonAsync(Guid id, CancellationToken ct)
    {
        var person = await db.People.Where(p => p.Id == id).Select(Projection).FirstOrDefaultAsync(ct);
        if (person is null) return null;

        var children = await db.People.Where(p => p.ParentPersonId == id).Select(Projection).ToListAsync(ct);

        var siblings = person.ParentPersonId is null
            ? []
            : await db.People.Where(p => p.ParentPersonId == person.ParentPersonId && p.Id != id)
                .Select(Projection).ToListAsync(ct);

        var photos = person.MemberId is null ? 0 :
            await db.PostImages.CountAsync(i => db.Posts.Any(p => p.Id == i.PostId && p.AuthorId == person.MemberId), ct);

        return new PersonPageDto(person, children, siblings, photos, 0);
    }
}
