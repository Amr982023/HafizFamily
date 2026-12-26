namespace Dafter.Application.Book;

public sealed record BookEvent(string Title, DateTimeOffset StartsAt, string? Place, int Headcount);
