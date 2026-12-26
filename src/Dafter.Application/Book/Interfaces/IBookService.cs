using Dafter.Application.Common;

namespace Dafter.Application.Book.Interfaces;

/// <summary>The year's book: what it holds, its counts, and the file itself.</summary>
public interface IBookService
{
    Task<BookData> CollectAsync(int year, CancellationToken ct);

    Task<BookSummary> SummaryAsync(int year, CancellationToken ct);

    Task<byte[]> ExportAsync(int year, CancellationToken ct);
}

public sealed record BookSummary(int Year, int Members, int Memories, int Photos, int Dishes, int Events);
