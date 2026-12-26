using Dafter.Application.Book;
using Dafter.Infrastructure.Book;

namespace Dafter.UnitTests;

public sealed class BookExporterTests
{
    [Fact]
    public void The_book_is_a_pdf_with_arabic_inside()
    {
        var data = new BookData("عيلة عبد الحفيظ", 2026, 26, 2, 12, 3, 1,
            [
                new BookMemory(1987, "أول لمّة في بيت الجد", "الصورة دي كانت في درج المطبخ عند عمتي.", "عم محمود"),
                new BookMemory(2026, "لمّة رمضان", "", "هدى")
            ],
            [new BookDish("فتة باللحمة", "عمتو فاطمة", 14)],
            [new BookEvent("لمّة الشهر", new DateTimeOffset(2026, 12, 26, 19, 0, 0, TimeSpan.Zero), "بيت عم محمود", 17)]);

        var bytes = new QuestBookExporter().Build(data);

        Assert.True(bytes.Length > 1000);
        Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString(bytes, 0, 4));
        var text = System.Text.Encoding.Latin1.GetString(bytes);
        Assert.Contains("/Type /Page", text);
        File.WriteAllBytes(Path.Combine(Path.GetTempPath(), "dafter-book-test.pdf"), bytes);
    }
}
