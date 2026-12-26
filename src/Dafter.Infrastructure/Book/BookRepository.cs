using Dafter.Domain.Book;
using Dafter.Domain.Calendar;
using Dafter.Domain.Members;
using Dafter.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Infrastructure.Book;

public sealed class BookRepository(AppDbContext db) : IBookRepository
{
    public async Task<IReadOnlyList<BookMemoryRow>> MemoriesAsync(int year, CancellationToken ct) =>
        await db.Memories
            .Where(m => m.DeletedAt == null && m.Year == year)
            .OrderBy(m => m.CreatedAt)
            .Select(m => new BookMemoryRow(m.Year, m.Title, m.Body,
                db.Members.Where(x => x.Id == m.CreatedById).Select(x => x.FullName).FirstOrDefault() ?? ""))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<BookDishRow>> DishesAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken ct) =>
        await db.Dishes
            .Where(d => d.DeletedAt == null && d.CreatedAt >= from && d.CreatedAt < to)
            .Select(d => new BookDishRow(d.Name,
                db.Members.Where(x => x.Id == d.OwnerId).Select(x => x.FullName).FirstOrDefault() ?? "",
                db.DishVotes.Count(v => v.DishId == d.Id)))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<BookEventRow>> EventsAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken ct) =>
        await db.Events
            .Where(e => e.StartsAt >= from && e.StartsAt < to && e.CancelledAt == null)
            .OrderBy(e => e.StartsAt)
            .Select(e => new BookEventRow(e.Title, e.StartsAt, e.Place,
                db.Rsvps.Where(r => r.EventId == e.Id && r.Answer == RsvpAnswer.Yes).Sum(r => (int?)r.Headcount) ?? 0))
            .ToListAsync(ct);

    public Task<int> ActiveMemberCountAsync(CancellationToken ct) =>
        db.Members.CountAsync(m => m.Status == MemberStatus.Active, ct);

    public async Task<int> PhotoCountAsync(int year, DateTimeOffset from, DateTimeOffset to, CancellationToken ct) =>
        await db.PostImages.CountAsync(i => db.Posts.Any(p => p.Id == i.PostId && p.CreatedAt >= from && p.CreatedAt < to), ct)
        + await db.MemoryImages.CountAsync(i => db.Memories.Any(m => m.Id == i.MemoryId && m.Year == year), ct);
}
