using NUnit.Framework;
using OpenQA.Selenium;
using TestAutomation.Core.Helpers;
using TestAutomation.Core.Pages;

namespace TestAutomation.Core.Controls;

/// <summary>An HTML table. Rows and columns are counted from 1. Override the locators for other markup.</summary>
public class TableBase : BasePage
{
    public TableBase(IWebElement table, WebDriver driver)
    {
        Table = table;
        Driver = driver;
    }

    protected IWebElement Table { get; }

    protected virtual By HeaderLocator => By.XPath(".//thead//th");

    protected virtual By RowLocator => By.CssSelector("tr[data-row-id]");

    protected virtual By CellLocator => By.CssSelector("td");

    public IReadOnlyList<IWebElement> GetColumns() => Table.FindElements(HeaderLocator);

    public List<string> GetColumnHeaderNames() => GetTextFromListElements(GetColumns());

    public string GetColumnHeaderName(int index) => GetColumnHeaderNames()[index - 1];

    public IWebElement GetColumnHeaderByName(string columnName) => GetColumns()[RequireColumn(columnName) - 1];

    /// <summary>Position of the column, or -1. Upper and lower case are the same.</summary>
    public int GetColumnIndex(string columnName) => TableLookup.IndexOf(GetColumnHeaderNames(), columnName);

    public bool IsColumnNameExist(string columnName) => GetColumnIndex(columnName) > 0;

    public int GetNumberOfCols() => GetColumns().Count;

    public int GetNumberOfRows() => GetRows().Count;

    public IReadOnlyList<IWebElement> GetRows() => Table.FindElements(RowLocator);

    public IWebElement GetRow(int rowIndex) => GetRows()[rowIndex - 1];

    public IWebElement GetCell(int colIndex, int rowIndex) => GetRow(rowIndex).FindElements(CellLocator)[colIndex - 1];

    public IWebElement GetCell(string columnName, int rowIndex) => GetCell(RequireColumn(columnName), rowIndex);

    public string GetCellValue(int colIndex, int rowIndex) => GetCell(colIndex, rowIndex).Text.Trim();

    public string GetCellValue(string columnName, int rowIndex) => GetCell(columnName, rowIndex).Text.Trim();

    /// <summary>The first row with this value in the column, or -1.</summary>
    public int FindRowIndexByCellValue(string columnName, string cellValue)
    {
        int column = RequireColumn(columnName);
        return Enumerable.Range(1, GetNumberOfRows()).FirstOrDefault(row => GetCellValue(column, row) == cellValue, -1);
    }

    /// <summary>The first element inside the table whose text contains the value.</summary>
    public IWebElement GetRowByValue(string value) =>
        Table.FindElement(By.XPath($".//div[contains(text(), {StringUtils.XpathExpression(value.Trim())})]"));

    public void ClickOnRowByIndex(int rowIndex) => GetRow(rowIndex).Click();

    public void ClickOnRowByValue(string value) => GetRowByValue(value).Click();

    /// <summary>For tables that load more rows while scrolling.</summary>
    public void ScrollToLastRow()
    {
        int before;
        IReadOnlyList<IWebElement> rows = GetRows();
        do
        {
            before = rows.Count;
            if (before > 0)
            {
                ScrollToElementByJavaScript(rows[^1]);
                WaitForBrowserUpdateView(Constants.Timeout1S);
                rows = GetRows();
            }
        }
        while (rows.Count > before);
    }

    public void VerifyCellValue(string columnName, int rowIndex, string expectedValue) =>
        Assert.That(GetCellValue(columnName, rowIndex), Is.EqualTo(expectedValue), $"{columnName} in row {rowIndex}");

    private int RequireColumn(string columnName) => TableLookup.Require(GetColumnHeaderNames(), columnName);
}

internal static class TableLookup
{
    /// <summary>Position counted from 1, or -1.</summary>
    public static int IndexOf(List<string> columnNames, string name)
    {
        int index = columnNames.FindIndex(column => column.Equals(name, StringComparison.OrdinalIgnoreCase));
        return index < 0 ? -1 : index + 1;
    }

    public static int Require(List<string> columnNames, string name)
    {
        int index = IndexOf(columnNames, name);
        return index > 0
            ? index
            : throw new NoSuchElementException($"No column '{name}'. Columns: {string.Join(", ", columnNames)}");
    }
}
