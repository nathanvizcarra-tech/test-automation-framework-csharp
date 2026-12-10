using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using ClosedXML.Excel;

namespace TestAutomation.Core.Helpers;

/// <summary>Turns the tables of HTML comparison reports into formatted Excel sheets.</summary>
public static class ExcelCreationHelper
{
    /// <summary>How a piece of text was marked in the HTML report.</summary>
    public enum DiffStyle
    {
        Default,
        Unchanged,
        Added,
        Removed,
    }

    public sealed record TextRun(string Text, DiffStyle Style = DiffStyle.Default);

    /// <summary>The rows of the first table in an HTML file or page; each cell is a list of text runs.</summary>
    public static List<List<List<TextRun>>> GetExcelDataFromHtml(string pathOrUrl)
    {
        string html = pathOrUrl.StartsWith("http", StringComparison.OrdinalIgnoreCase)
            ? Download(pathOrUrl)
            : File.ReadAllText(pathOrUrl);
        IElement? table = new HtmlParser().ParseDocument(html).QuerySelector("table");
        return table == null
            ? []
            : [.. table.QuerySelectorAll("tr").Select(row => row.QuerySelectorAll("th, td").Select(ParseCell).ToList())];
    }

    /// <summary>Adds a column with the same value in every row, e.g. the language or page a report is about.</summary>
    public static void AddColumn(List<List<List<TextRun>>> rows, string header, string value)
    {
        for (int i = 0; i < rows.Count; i++)
        {
            rows[i].Add([new TextRun(i == 0 ? header : value)]);
        }
    }

    /// <summary>Writes one sheet per entry: wrapped text, coloured differences and a filter on the header row.</summary>
    /// <param name="excelPath">File to write.</param>
    /// <param name="sheets">Sheet name and rows.</param>
    /// <param name="columnWidths">Widths in characters; null leaves a column at its default width.</param>
    public static void Save(
        string excelPath, IReadOnlyDictionary<string, List<List<List<TextRun>>>> sheets, params double?[] columnWidths)
    {
        using var workbook = new XLWorkbook();
        foreach ((string name, List<List<List<TextRun>>> rows) in sheets)
        {
            IXLWorksheet sheet = workbook.AddWorksheet(name);
            for (int row = 0; row < rows.Count; row++)
            {
                for (int column = 0; column < rows[row].Count; column++)
                {
                    WriteCell(sheet.Cell(row + 1, column + 1), rows[row][column]);
                }
            }
            if (rows.Count > 0 && rows[0].Count > 0)
            {
                sheet.Range(1, 1, rows.Count, rows[0].Count).SetAutoFilter();
            }
            for (int column = 0; column < columnWidths.Length; column++)
            {
                if (columnWidths[column] is { } width)
                {
                    sheet.Column(column + 1).Width = width;
                }
            }
        }
        workbook.SaveAs(excelPath);
    }

    private static string Download(string url)
    {
        using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(Constants.Timeout30S) };
        return client.GetStringAsync(url).GetAwaiter().GetResult();
    }

    private static List<TextRun> ParseCell(IElement cell)
    {
        IHtmlCollection<IElement> spans = cell.QuerySelectorAll("span");
        return spans.Length == 0
            ? [new TextRun(StringUtils.NormalizeSpace(cell.TextContent))]
            : [.. spans.Select(span => new TextRun(StringUtils.NormalizeSpace(span.TextContent), StyleOf(span)))];
    }

    private static DiffStyle StyleOf(IElement span) =>
        span.ClassList.Contains("diff-removed") ? DiffStyle.Removed
        : span.ClassList.Contains("diff-added") ? DiffStyle.Added
        : span.ClassList.Contains("diff-normal") ? DiffStyle.Unchanged
        : DiffStyle.Default;

    private static void WriteCell(IXLCell cell, List<TextRun> runs)
    {
        cell.Style.Alignment.WrapText = true;
        IXLRichText richText = cell.GetRichText();
        foreach (TextRun run in runs.Where(run => run.Text.Length > 0))
        {
            IXLRichString text = richText.AddText(run.Text);
            text.SetFontColor(run.Style switch
            {
                DiffStyle.Removed => XLColor.Red,
                DiffStyle.Added => XLColor.Green,
                DiffStyle.Unchanged => XLColor.Gray,
                _ => XLColor.Black,
            });
            text.SetStrikethrough(run.Style == DiffStyle.Removed);
        }
    }
}
