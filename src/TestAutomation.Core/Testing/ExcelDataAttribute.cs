using System.Text.Json.Nodes;
using NUnit.Framework;
using NUnit.Framework.Interfaces;
using NUnit.Framework.Internal;
using NUnit.Framework.Internal.Builders;
using TestAutomation.Core.Helpers;

namespace TestAutomation.Core.Testing;

/// <summary>
/// Runs a test once per row of an Excel sheet. The method takes one <c>IReadOnlyDictionary&lt;string, string&gt;</c>
/// and is named <c>TC_&lt;priority&gt;_&lt;PROJECT&gt;_&lt;AREA&gt;_&lt;MODULE&gt;_&lt;NUMBER&gt;_&lt;Description&gt;</c>.
/// Parts 2 to 5, e.g. <c>SAMPLE_WEB_HOME_001</c>, are the key in <c>data/TestDataNew.json</c> or
/// <c>data/TestDataAPI.json</c>, which names the workbook, the sheet and optionally the rows.
/// Rows with <c>skip</c> in the column <c>executeTest</c> are reported as skipped.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class ExcelDataAttribute : NUnitAttribute, ITestBuilder, IImplyFixture
{
    private const string ExecuteColumn = "executeTest";

    public IEnumerable<TestMethod> BuildFrom(IMethodInfo method, Test? suite)
    {
        var builder = new NUnitTestCaseBuilder();
        return GetCases(method.Name).Select(parameters => builder.BuildTestMethod(method, suite, parameters));
    }

    /// <summary>The key of the test data in the name of a test method.</summary>
    public static string GetTestCaseId(string methodName)
    {
        string[] parts = methodName.Split('_');
        return parts.Length >= 6
            ? string.Join('_', parts[2..6])
            : throw new ArgumentException(
                $"'{methodName}' is not named TC_<priority>_<PROJECT>_<AREA>_<MODULE>_<NUMBER>_<Description>");
    }

    /// <summary>
    /// Row numbers, counted from 1, for text such as <c>2</c>, <c>1,3</c>, <c>2-4</c> or <c>1,3-5</c>;
    /// every row when the text is empty.
    /// </summary>
    public static IEnumerable<int> ParseRows(string? specificRows, int rowCount)
    {
        if (string.IsNullOrWhiteSpace(specificRows))
        {
            return Enumerable.Range(1, rowCount);
        }
        List<int> rows = [.. specificRows.Split(',').SelectMany(part =>
        {
            int[] ends = [.. part.Split('-').Select(int.Parse)];
            return Enumerable.Range(ends[0], ends[^1] - ends[0] + 1);
        })];
        return rows.TrueForAll(row => row >= 1 && row <= rowCount)
            ? rows
            : throw new ArgumentException($"specificRows '{specificRows}' is outside the {rowCount} data rows");
    }

    private static List<TestCaseParameters> GetCases(string methodName)
    {
        try
        {
            string id = GetTestCaseId(methodName);
            JsonNode entry = new[] { Constants.ApiTestDataPath, Constants.UiTestDataPath }
                .Where(File.Exists)
                .Select(path => JsonHelper.ReadObject(path)[id])
                .FirstOrDefault(node => node != null)
                ?? throw new KeyNotFoundException($"'{id}' is not in TestDataNew.json or TestDataAPI.json");
            using var excel = new ExcelHelper(entry["xlFilePath"]!.GetValue<string>());
            List<Dictionary<string, string>> data = excel.GetRows(entry["sheetName"]!.GetValue<string>());
            return [.. ParseRows(entry["specificRows"]?.ToString(), data.Count)
                .Select(row => CreateCase(methodName, row, data[row - 1]))];
        }
        catch (Exception e)
        {
            // Reported as a test that cannot run, instead of a test that silently disappears
            return [new TestCaseParameters(e)];
        }
    }

    private static TestCaseParameters CreateCase(string methodName, int row, Dictionary<string, string> data)
    {
        var parameters = new TestCaseParameters([data]) { TestName = $"{methodName}(row {row})" };
        if (data.GetValueOrDefault(ExecuteColumn, "").Trim().Equals("skip", StringComparison.OrdinalIgnoreCase))
        {
            parameters.RunState = RunState.Ignored;
            parameters.Properties.Set(PropertyNames.SkipReason, $"The data row has {ExecuteColumn}=skip");
        }
        return parameters;
    }
}
