using Dafter.Domain.Tree;
using Dafter.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Infrastructure.Tree;

public sealed class TreeRepository(AppDbContext db) : GenericRepository<Person>(db), ITreeRepository
{
    public async Task<IReadOnlyList<Person>> AllAsync(CancellationToken ct) =>
        await db.People.OrderBy(p => p.BirthYear).ToListAsync(ct);

    public async Task<IReadOnlyList<Person>> ChildrenAsync(Guid parentId, CancellationToken ct) =>
        await db.People.Where(p => p.ParentPersonId == parentId).ToListAsync(ct);

    public async Task<IReadOnlyList<Person>> SiblingsAsync(Guid parentId, Guid exceptId, CancellationToken ct) =>
        await db.People.Where(p => p.ParentPersonId == parentId && p.Id != exceptId).ToListAsync(ct);

    public Task<int> PhotoCountForMemberAsync(Guid memberId, CancellationToken ct) =>
        db.PostImages.CountAsync(i => db.Posts.Any(p => p.Id == i.PostId && p.AuthorId == memberId), ct);

    public async Task<IReadOnlyList<Person>> AllTrackedAsync(CancellationToken ct) => await db.People.ToListAsync(ct);

    public async Task<IReadOnlyList<Guid>> ExistingMemberIdsAsync(IReadOnlyList<Guid> memberIds, CancellationToken ct) =>
        memberIds.Count == 0
            ? []
            : await db.Members.Where(m => memberIds.Contains(m.Id)).Select(m => m.Id).ToListAsync(ct);

    public async Task AddPersonAsync(Person person, CancellationToken ct) => await db.People.AddAsync(person, ct);

    public async Task AddSuggestionAsync(TreeSuggestion suggestion, CancellationToken ct) =>
        await db.TreeSuggestions.AddAsync(suggestion, ct);

    public Task<TreeSuggestion?> FindSuggestionAsync(Guid suggestionId, CancellationToken ct) =>
        db.TreeSuggestions.FirstOrDefaultAsync(s => s.Id == suggestionId, ct);

    public async Task<IReadOnlyList<SuggestionRow>> PendingAsync(CancellationToken ct) =>
        await db.TreeSuggestions.Where(s => s.ReviewedAt == null).OrderBy(s => s.CreatedAt)
            .Select(s => new SuggestionRow(s.Id, s.MemberId, s.PersonId, s.Payload, s.CreatedAt))
            .ToListAsync(ct);
}
