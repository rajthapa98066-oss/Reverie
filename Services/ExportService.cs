using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using Reverie.Models;
using Colors = QuestPDF.Helpers.Colors;

namespace Reverie.Services
{
    public class ExportService
    {
        public ExportService()
        {
            QuestPDF.Settings.License = LicenseType.Community;
        }

        public byte[] GeneratePdf(List<JournalEntry> entries, DateTime startDate, DateTime endDate)
        {
            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(2, Unit.Centimetre);
                    page.PageColor(Colors.White);
                    page.DefaultTextStyle(x => x.FontSize(11).FontFamily(Fonts.Arial));

                    page.Header()
                        .Text($"Reverie Journal Export: {startDate:d} - {endDate:d}")
                        .SemiBold().FontSize(16).FontColor(Colors.Blue.Medium);

                    page.Content().PaddingVertical(1, Unit.Centimetre).Column(column =>
                    {
                        foreach (var entry in entries)
                        {
                            column.Item().PaddingBottom(1, Unit.Centimetre).Column(entryCol =>
                            {
                                // Date Header
                                entryCol.Item().Text(entry.EntryDate.ToLongDateString())
                                    .FontSize(14).Bold().FontColor(Colors.Grey.Darken3);

                                // Title
                                if (!string.IsNullOrEmpty(entry.Title))
                                {
                                    entryCol.Item().Text(entry.Title)
                                        .FontSize(12).SemiBold().FontColor(Colors.Black);
                                }
                                
                                // Meta (Moods/Tags)
                                entryCol.Item().PaddingBottom(5).Row(row => 
                                {
                                    if(entry.Moods != null && entry.Moods.Any())
                                    {
                                        var moods = string.Join(", ", entry.Moods.Select(m => m.Mood?.Name));
                                        row.RelativeItem().Text($"Moods: {moods}").FontSize(10).Italic().FontColor(Colors.Grey.Darken2);
                                    }
                                    
                                    if (entry.Tags != null && entry.Tags.Any())
                                    {
                                        var tags = string.Join(", ", entry.Tags.Select(t => t.Tag?.Name));
                                        row.RelativeItem().AlignRight().Text($"Tags: {tags}").FontSize(10).Italic().FontColor(Colors.Grey.Darken2);
                                    }
                                });

                                // Content
                                // Strip HTML for readablity in PDF (Simple Regex)
                                var text = System.Text.RegularExpressions.Regex.Replace(entry.ContentMarkdown, "<br>", "\n");
                                text = System.Text.RegularExpressions.Regex.Replace(text, "<p>", "\n");
                                text = System.Text.RegularExpressions.Regex.Replace(text, "<.*?>", string.Empty);
                                text = System.Net.WebUtility.HtmlDecode(text);
                                
                                entryCol.Item().Text(text).FontSize(11);
                                
                                entryCol.Item().LineHorizontal(1).LineColor(Colors.Grey.Lighten2);
                            });
                        }
                        
                        if (!entries.Any())
                        {
                            column.Item().Text("No entries found for this period.").FontSize(12).Italic();
                        }
                    });

                    page.Footer()
                        .AlignCenter()
                        .Text(x =>
                        {
                            x.Span("Page ");
                            x.CurrentPageNumber();
                        });
                });
            });

            return document.GeneratePdf();
        }
    }
}
