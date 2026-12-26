using Dafter.Application.Common;
using Microsoft.EntityFrameworkCore;

using Dafter.Application.Book.Interfaces;

namespace Dafter.Application.Book;

/// <summary>Collects the year from every section, then hands it to the exporter.</summary>
public sealed class BookAssembler(IAppDbContext db, IBookExporter exporter) : IBookAssembler
{
    public async Task<BookData> CollectAsync(int year, CancellationToken ct)
    {
        var from = new DateTimeOffset(new DateTime(year, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        var to = from.AddYears(1);

        var memories = await db.Memories
            .Where(m => m.DeletedAt == null && m.Year == year)
            .OrderBy(m => m.CreatedAt)
            .Select(m => new BookMemory(m.Year, m.Title, m.Body,
                db.Members.Where(x => x.Id == m.CreatedById).Select(x => x.FullName).FirstOrDefault() ?? ""))
            .ToListAsync(ct);

        var dishes = await db.Dishes
            .Where(d => d.DeletedAt == null && d.CreatedAt >= from && d.CreatedAt < to)
            .Select(d => new BookDish(d.Name,
                db.Members.Where(x => x.Id == d.OwnerId).Select(x => x.FullName).FirstOrDefault() ?? "",
                db.DishVotes.Count(v => v.DishId == d.Id)))
            .ToListAsync(ct);

        var events = await db.Events
            .Where(e => e.StartsAt >= from && e.StartsAt < to && e.CancelledAt == null)
            .OrderBy(e => e.StartsAt)
            .Select(e => new BookEvent(e.Title, e.StartsAt, e.Place,
                db.Rsvps.Where(r => r.EventId == e.Id && r.Answer == Domain.Calendar.RsvpAnswer.Yes).Sum(r => (int?)r.Headcount) ?? 0))
            .ToListAsync(ct);

        var memberCount = await db.Members.CountAsync(m => m.Status == Domain.Members.MemberStatus.Active, ct);
        var photoCount = await db.PostImages.CountAsync(i => db.Posts.Any(p => p.Id == i.PostId && p.CreatedAt >= from && p.CreatedAt < to), ct)
                         + await db.MemoryImages.CountAsync(i => db.Memories.Any(m => m.Id == i.MemoryId && m.Year == year), ct);

        return new BookData("عيلة عبد الحفيظ", year, memberCount, memories.Count, photoCount,
            dishes.Count, events.Count, memories,
            dishes.OrderByDescending(d => d.Votes).Take(10).ToList(), events);
    }

    public sealed record BookSummary(int Year, int Members, int Memories, int Photos, int Dishes, int Events);

    public async Task<BookSummary> SummaryAsync(int year, CancellationToken ct)
    {
        var data = await CollectAsync(year, ct);
        return new BookSummary(data.Year, data.MemberCount, data.MemoryCount, data.PhotoCount, data.DishCount, data.EventCount);
    }

    public async Task<byte[]> ExportAsync(int year, CancellationToken ct) =>
        exporter.Build(await CollectAsync(year, ct));
}
