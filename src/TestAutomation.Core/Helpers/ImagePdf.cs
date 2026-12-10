using SkiaSharp;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Fonts.Standard14Fonts;
using UglyToad.PdfPig.Writer;

namespace TestAutomation.Core.Helpers;

/// <summary>Builds a PDF that shows the PNG files of one or more folders side by side, one column per folder.</summary>
public static class ImagePdf
{
    private const double Margin = 36;
    private const double HeaderHeight = 20;
    private const double Gap = 6;
    private const double FontSize = 10;

    private static readonly LogHelper Logger = LogHelper.For(typeof(ImagePdf));

    /// <param name="fileName">PDF to write.</param>
    /// <param name="scalePercent">Size of the pictures; they are made smaller when they do not fit their column.</param>
    /// <param name="columns">Title and folder of each column.</param>
    /// <returns>True when every folder holds the same number of pictures.</returns>
    public static bool Create(string fileName, int scalePercent, params (string Title, string Folder)[] columns)
    {
        string[][] images = [.. columns.Select(column => Directory
            .GetFiles(column.Folder, "*.png", SearchOption.AllDirectories).Order(StringComparer.Ordinal).ToArray())];
        string[] titles = [.. columns.Select(column => column.Title)];

        using var document = new PdfDocumentBuilder();
        PdfDocumentBuilder.AddedFont font = document.AddStandard14Font(Standard14Font.TimesRoman);
        PdfPageBuilder page = AddPage(document, font, titles, out double top);
        double columnWidth = (page.PageSize.Width - 2 * Margin) / columns.Length;
        double maxHeight = top - Margin;

        for (int row = 0; row < images.Max(files => files.Length); row++)
        {
            (byte[]? Png, double Width, double Height)[] cells =
                [.. images.Select(files => Measure(files.ElementAtOrDefault(row), scalePercent, columnWidth - Gap, maxHeight))];
            double rowHeight = cells.Max(cell => cell.Height);
            if (top - rowHeight < Margin)
            {
                page = AddPage(document, font, titles, out top);
            }
            for (int column = 0; column < cells.Length; column++)
            {
                (byte[]? png, double width, double height) = cells[column];
                double left = Margin + column * columnWidth;
                if (png == null)
                {
                    page.AddText("Not found", FontSize, new PdfPoint(left, top - FontSize), font);
                }
                else
                {
                    page.AddPng(png, new PdfRectangle(left, top - height, left + width, top));
                }
            }
            top -= rowHeight + Gap;
        }
        File.WriteAllBytes(fileName, document.Build());
        Logger.Info("Created {File:l}", fileName);

        int[] counts = [.. images.Select(files => files.Length)];
        bool sameCount = counts.Distinct().Count() == 1;
        if (!sameCount)
        {
            Logger.Warn("The folders hold different numbers of screenshots: {Counts:l}", string.Join(", ", counts));
        }
        return sameCount;
    }

    private static PdfPageBuilder AddPage(
        PdfDocumentBuilder document, PdfDocumentBuilder.AddedFont font, string[] titles, out double top)
    {
        PdfPageBuilder page = document.AddPage(PageSize.A4);
        double columnWidth = (page.PageSize.Width - 2 * Margin) / titles.Length;
        double headerTop = page.PageSize.Height - Margin;
        for (int i = 0; i < titles.Length; i++)
        {
            page.AddText(titles[i], FontSize, new PdfPoint(Margin + i * columnWidth, headerTop - FontSize), font);
        }
        top = headerTop - HeaderHeight;
        return page;
    }

    private static (byte[]? Png, double Width, double Height) Measure(
        string? path, int scalePercent, double maxWidth, double maxHeight)
    {
        if (path == null)
        {
            return (null, 0, HeaderHeight);
        }
        byte[] png = File.ReadAllBytes(path);
        SKImageInfo size = SKBitmap.DecodeBounds(png);
        double scale = Math.Min(scalePercent / 100.0, Math.Min(maxWidth / size.Width, maxHeight / size.Height));
        return (png, size.Width * scale, size.Height * scale);
    }
}
