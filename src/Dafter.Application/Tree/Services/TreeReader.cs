using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Application.Tree.Interfaces;
using Dafter.Domain.Common;
using Dafter.Domain.Tree;

namespace Dafter.Application.Tree;

public sealed class TreeReader(IUnitOfWork unitOfWork) : ITreeReader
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

    private static PersonDto ToDto(Person p) =>
        new(p.Id, p.FullName, p.MemberId, p.ParentPersonId, p.BirthYear, p.DeathYear, p.Relation, p.City, p.Note,
            p.PhotoImageId, p.SpouseName, p.Gender);
}
