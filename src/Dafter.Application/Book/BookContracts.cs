namespace Dafter.Application.Book;

public interface IBookExporter
{
    byte[] Build(BookData data);
}
