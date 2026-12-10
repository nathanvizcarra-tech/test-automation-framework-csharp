using System.Globalization;
using ClosedXML.Excel;

namespace TestAutomation.Core.Helpers;

/// <summary>Reads test data from a workbook. Row and column numbers start at 0; row 0 holds the column names.</summary>
public sealed class ExcelHelper : IDisposable
{
    private readonly XLWorkbook _workbook;

    /// <param name="path">Path below the <c>Resources</c> folder, or an absolute path.</param>
    public ExcelHelper(string path)
    {
        // Shared, so the data can be read while the file is open in Excel
        using var file = new FileStream(FileUtils.GetResourcePath(path), FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        _workbook = new XLWorkbook(file);
    }

    public int GetRowCount(string sheetName) => Sheet(sheetName).LastRowUsed()?.RowNumber() ?? 0;

    public int GetColumnCount(string sheetName) => Sheet(sheetName).Row(1).LastCellUsed()?.Address.ColumnNumber ?? 0;

    public List<string> GetColumnNames(string sheetName) =>
        [.. Enumerable.Range(0, GetColumnCount(sheetName)).Select(column => GetCellData(sheetName, column, 0).Trim())];

    public string GetCellData(string sheetName, int column, int row) => ToText(Sheet(sheetName).Cell(row + 1, column + 1));

    public string GetCellData(string sheetName, string columnName, int row) =>
        GetCellData(sheetName, ColumnIndex(sheetName, columnName), row);

    /// <summary>All data rows of a sheet as column name → text. Column names are not case-sensitive.</summary>
    public List<Dictionary<string, string>> GetRows(string sheetName)
    {
        List<string> columns = GetColumnNames(sheetName);
        int rowCount = GetRowCount(sheetName);
        var rows = new List<Dictionary<string, string>>();
        for (int row = 1; row < rowCount; row++)
        {
            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (int column = 0; column < columns.Count; column++)
            {
                values[columns[column]] = GetCellData(sheetName, column, row);
            }
            rows.Add(values);
        }
        return rows;
    }

    /// <summary>Changes one cell; call <see cref="SaveAs"/> to keep it.</summary>
    public void SetCellData(string sheetName, string columnName, int row, string value) =>
        Sheet(sheetName).Cell(row + 1, ColumnIndex(sheetName, columnName) + 1).SetValue(value);

    public void SaveAs(string path) => _workbook.SaveAs(path);

    public void Dispose() => _workbook.Dispose();

    private IXLWorksheet Sheet(string sheetName) =>
        _workbook.TryGetWorksheet(sheetName, out IXLWorksheet? sheet)
            ? sheet
            : throw new ArgumentException(
                $"No sheet '{sheetName}'. Sheets: {string.Join(", ", _workbook.Worksheets.Select(s => s.Name))}");

    private int ColumnIndex(string sheetName, string columnName)
    {
        int index = GetColumnNames(sheetName)
            .FindIndex(name => name.Equals(columnName.Trim(), StringComparison.OrdinalIgnoreCase));
        return index >= 0 ? index : throw new ArgumentException($"No column '{columnName}' in sheet '{sheetName}'");
    }

    private static string ToText(IXLCell cell)
    {
        XLCellValue value = cell.Value;
        return value.Type switch
        {
            XLDataType.Blank => "",
            XLDataType.DateTime => value.GetDateTime().ToString("dd/MM/yy", CultureInfo.InvariantCulture),
            XLDataType.Boolean => value.GetBoolean() ? "true" : "false",
            _ => value.ToString(CultureInfo.InvariantCulture),
        };
    }
}
