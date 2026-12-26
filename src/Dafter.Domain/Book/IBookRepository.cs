namespace Dafter.Domain.Book;

public sealed record BookMemoryRow(int Year, string Title, string Body, string AuthorName);

public sealed record BookDishRow(string Name, string OwnerName, int Votes);

public sealed record BookEventRow(string Title, DateTimeOffset StartsAt, string? Place, int Headcount);

/// <summary>Everything the year's book is built from, gathered in one pass.</summary>
public interface IBookRepository
{
    Task<IReadOnlyList<BookMemoryRow>> MemoriesAsync(int year, CancellationToken ct);

    Task<IReadOnlyList<BookDishRow>> DishesAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken ct);

    Task<IReadOnlyList<BookEventRow>> EventsAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken ct);

    Task<int> ActiveMemberCountAsync(CancellationToken ct);

    Task<int> PhotoCountAsync(int year, DateTimeOffset from, DateTimeOffset to, CancellationToken ct);
}
