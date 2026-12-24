namespace Dafter.Application.Book;

public sealed record BookMemory(int Year, string Title, string Body, string AddedBy);

public sealed record BookDish(string Name, string Owner, int Votes);

public sealed record BookEvent(string Title, DateTimeOffset StartsAt, string? Place, int Headcount);

public sealed record BookData(
    string FamilyName,
    int Year,
    int MemberCount,
    int MemoryCount,
    int PhotoCount,
    int DishCount,
    int EventCount,
    IReadOnlyList<BookMemory> Memories,
    IReadOnlyList<BookDish> TopDishes,
    IReadOnlyList<BookEvent> Events);

public interface IBookExporter
{
    byte[] Build(BookData data);
}
