using Dafter.Application.Common;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Book.Interfaces;

public interface IBookAssembler
{
    Task<BookData> CollectAsync(int year, CancellationToken ct);
        sealed record BookSummary(int Year, int Members, int Memories, int Photos, int Dishes, int Events);
    Task<BookAssembler.BookSummary> SummaryAsync(int year, CancellationToken ct);
    Task<byte[]> ExportAsync(int year, CancellationToken ct);
}
