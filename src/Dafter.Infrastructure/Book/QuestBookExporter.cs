using Dafter.Application.Book;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Dafter.Infrastructure.Book;

/// <summary>
/// The yearly notebook as a PDF: same paper, same face, right to left.
/// Generated on demand from the database, never stored.
/// </summary>
public sealed class QuestBookExporter : IBookExporter
{
    private const string Paper = "#F7F1E1";
    private const string Ink = "#2A251F";
    private const string Soft = "#6E6455";
    private const string Gold = "#C49A4E";
    private const string Leather = "#43291F";
    private const string Stamp = "#8E3B2E";

    static QuestBookExporter()
    {
        QuestPDF.Settings.License = LicenseType.Community;
        RegisterFonts();
    }

    /// <summary>The Arabic face ships inside the assembly, so the PDF looks the same on any host.</summary>
    private static void RegisterFonts()
    {
        var assembly = typeof(QuestBookExporter).Assembly;
        foreach (var name in assembly.GetManifestResourceNames())
        {
            if (!name.EndsWith(".ttf", StringComparison.OrdinalIgnoreCase)) continue;
            using var stream = assembly.GetManifestResourceStream(name);
            if (stream is not null) QuestPDF.Drawing.FontManager.RegisterFont(stream);
        }
    }

    public byte[] Build(BookData data)
    {
        return Document.Create(document =>
        {
            document.Page(page =>
            {
                page.Size(PageSizes.A5);
                page.Margin(28);
                page.PageColor(Leather);
                page.ContentFromRightToLeft();
                page.DefaultTextStyle(t => t.FontFamily("Amiri").FontColor("#E7C88C").FontSize(14));

                page.Content().Column(column =>
                {
                    column.Spacing(14);
                    column.Item().PaddingTop(80).AlignCenter().Text("دفتر العيلة").FontSize(40).Bold();
                    column.Item().AlignCenter().Text(data.FamilyName).FontSize(18);
                    column.Item().AlignCenter().PaddingVertical(20).Text(Ar(data.Year.ToString())).FontSize(30);
                    column.Item().AlignCenter().Text("من الموقع، مش من إيد حد").FontSize(11).FontColor("#E0C489");
                });
            });

            document.Page(page =>
            {
                Setup(page, "السنة في صفحتين");
                page.Content().Column(column =>
                {
                    column.Spacing(10);
                    column.Item().Text($"عيلة {Ar(data.MemberCount.ToString())} عضو").FontSize(13);
                    column.Item().Text($"ذكريات: {Ar(data.MemoryCount.ToString())} · صور: {Ar(data.PhotoCount.ToString())}").FontSize(13);
                    column.Item().Text($"أطباق: {Ar(data.DishCount.ToString())} · مناسبات: {Ar(data.EventCount.ToString())}").FontSize(13);
                    column.Item().PaddingTop(10).Text("المناسبات").FontSize(18).Bold();
                    foreach (var evt in data.Events)
                        column.Item().Text($"• {evt.Title} — {Ar(evt.StartsAt.ToString("yyyy-MM-dd"))} — {Ar(evt.Headcount.ToString())} حاضر").FontSize(11);
                });
            });

            if (data.Memories.Count > 0)
            {
                document.Page(page =>
                {
                    Setup(page, "الذكريات");
                    page.Content().Column(column =>
                    {
                        column.Spacing(12);
                        foreach (var memory in data.Memories.Take(12))
                        {
                            column.Item().Text($"{Ar(memory.Year.ToString())} — {memory.Title}").FontSize(16).Bold();
                            if (!string.IsNullOrWhiteSpace(memory.Body))
                                column.Item().Text(memory.Body).FontSize(11).FontColor(Soft);
                            column.Item().Text($"أضافها {memory.AddedBy}").FontSize(9).FontColor(Stamp);
                        }
                    });
                });
            }

            if (data.TopDishes.Count > 0)
            {
                document.Page(page =>
                {
                    Setup(page, "أطباق السنة");
                    page.Content().Column(column =>
                    {
                        column.Spacing(8);
                        foreach (var dish in data.TopDishes)
                            column.Item().Text($"{dish.Name} — {dish.Owner} — {Ar(dish.Votes.ToString())} صوت").FontSize(13);
                    });
                });
            }
        }).GeneratePdf();
    }

    private static string Ar(string value) =>
        string.Create(value.Length, value, (span, source) =>
        {
            for (var i = 0; i < source.Length; i++)
                span[i] = source[i] is >= '0' and <= '9' ? (char)('٠' + (source[i] - '0')) : source[i];
        });

    private static void Setup(PageDescriptor page, string heading)
    {
        page.Size(PageSizes.A5);
        page.Margin(24);
        page.PageColor(Paper);
        page.ContentFromRightToLeft();
        page.DefaultTextStyle(t => t.FontFamily("Amiri").FontColor(Ink).FontSize(12));

        page.Header().Column(column =>
        {
            column.Item().Text(heading).FontSize(22).Bold().FontColor(Ink);
            column.Item().PaddingTop(4).LineHorizontal(1).LineColor(Gold);
        });

        page.Footer().ContentFromLeftToRight().AlignCenter().Text(text =>
        {
            text.DefaultTextStyle(t => t.FontSize(9).FontColor(Soft));
            text.CurrentPageNumber();
            text.Span(" / ");
            text.TotalPages();
        });
    }
}
