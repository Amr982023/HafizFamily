using Dafter.Application.Book.Interfaces;
using Dafter.Application.Common;
using Dafter.Domain.Book;
using Dafter.Domain.Common;

namespace Dafter.Application.Book;

/// <summary>Collects the year from every section, then hands it to the exporter.</summary>
public sealed class BookAssembler(IUnitOfWork unitOfWork, IBookExporter exporter) : IBookAssembler
{
    public async Task<BookData> CollectAsync(int year, CancellationToken ct)
    {
        var from = new DateTimeOffset(new DateTime(year, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        var to = from.AddYears(1);

        var memories = await unitOfWork.Book.MemoriesAsync(year, ct);
        var dishes = await unitOfWork.Book.DishesAsync(from, to, ct);
        var events = await unitOfWork.Book.EventsAsync(from, to, ct);
        var memberCount = await unitOfWork.Book.ActiveMemberCountAsync(ct);
        var photoCount = await unitOfWork.Book.PhotoCountAsync(year, from, to, ct);

        return new BookData("عيلة عبد الحفيظ", year, memberCount, memories.Count, photoCount,
            dishes.Count, events.Count,
            memories.Select(m => new BookMemory(m.Year, m.Title, m.Body, m.AuthorName)).ToList(),
            dishes.OrderByDescending(d => d.Votes).Take(10).Select(d => new BookDish(d.Name, d.OwnerName, d.Votes)).ToList(),
            events.Select(e => new BookEvent(e.Title, e.StartsAt, e.Place, e.Headcount)).ToList());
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
