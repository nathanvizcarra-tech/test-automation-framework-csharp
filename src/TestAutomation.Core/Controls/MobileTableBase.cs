using NUnit.Framework;
using OpenQA.Selenium;
using OpenQA.Selenium.Appium;
using TestAutomation.Core.Helpers;
using TestAutomation.Core.Pages;

namespace TestAutomation.Core.Controls;

/// <summary>A list or table of a native app. Rows and columns are counted from 1.</summary>
public abstract class MobileTableBase : NativeBasePage
{
    protected MobileTableBase(AppiumDriver driver, IWebElement table)
    {
        Driver = driver;
        Table = table;
    }

    protected IWebElement Table { get; }

    /// <summary>By default every cell is taken for a header; override this for the app's own layout.</summary>
    public virtual IReadOnlyList<IWebElement> GetColumns() => FindCells(Table);

    public virtual IReadOnlyList<IWebElement> GetRows() => FindCells(Table);

    public List<string> GetColumnHeaderNames() => GetTextFromListElements(GetColumns());

    public int GetColumnIndex(string columnName) => TableLookup.IndexOf(GetColumnHeaderNames(), columnName);

    public bool IsColumnNameExist(string columnName) => GetColumnIndex(columnName) > 0;

    public int GetNumberOfCols() => GetColumns().Count;

    public int GetNumberOfRows() => GetRows().Count;

    public IWebElement GetRow(int rowIndex) => GetRows()[rowIndex - 1];

    public IWebElement GetCell(int colIndex, int rowIndex) => FindCells(GetRow(rowIndex))[colIndex - 1];

    public IWebElement GetCell(string columnName, int rowIndex) =>
        GetCell(TableLookup.Require(GetColumnHeaderNames(), columnName), rowIndex);

    public string GetCellValue(string columnName, int rowIndex) => GetCell(columnName, rowIndex).Text.Trim();

    /// <summary>The first row with this value in the column, or -1.</summary>
    public int FindRowIndexByCellValue(string columnName, string cellValue)
    {
        int column = TableLookup.Require(GetColumnHeaderNames(), columnName);
        return Enumerable.Range(1, GetNumberOfRows())
            .FirstOrDefault(row => GetCell(column, row).Text.Trim() == cellValue, -1);
    }

    public void VerifyCellValue(string columnName, int rowIndex, string expectedValue) =>
        Assert.That(GetCellValue(columnName, rowIndex), Is.EqualTo(expectedValue), $"{columnName} in row {rowIndex}");

    public IWebElement GetRowByValue(string value) => Table.FindElement(RowByValue(value));

    public void ClickOnRowByIndex(int rowIndex) => GetRow(rowIndex).Click();

    public void ClickOnRowByValue(string value) => GetRowByValue(value).Click();

    /// <summary>Scrolls the table until the row is there; fails the test at the end of the table.</summary>
    public void ScrollToElementByName(string name)
    {
        if (!IsIos)
        {
            string tableId = Table.GetAttribute("resourceId") ?? "";
            WaitForElementPresent(MobileBy.AndroidUIAutomator(
                $"new UiScrollable(new UiSelector().resourceId(\"{tableId}\"))"
                + $".scrollIntoView(new UiSelector().textContains(\"{name.Trim()}\"))"));
            return;
        }
        string? previousLast = null;
        while (Table.FindElements(RowByValue(name)).Count == 0)
        {
            string last = GetRows()[^1].Text;
            if (last == previousLast)
            {
                Logger.Fail($"Scrolled to the end of the table without finding '{name}'");
            }
            previousLast = last;
            Mobile("scroll", ("elementId", IdOf(Table)), ("direction", "down"));
        }
    }

    private IReadOnlyList<IWebElement> FindCells(IWebElement parent) => parent.FindElements(By.XPath(CellXpath));

    private By RowByValue(string value) =>
        By.XPath($"{CellXpath}[contains({(IsIos ? "@name" : "@content-desc")}, {StringUtils.XpathExpression(value.Trim())})]");
}
