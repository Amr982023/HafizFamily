namespace Dafter.Application.Book;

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
