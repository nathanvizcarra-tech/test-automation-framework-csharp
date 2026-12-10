using NUnit.Framework;
using TestAutomation.Core.Testing;
using TestAutomation.Tests.PageObjects.Sample;

namespace TestAutomation.Tests.TestCases.Sample;

/// <summary>Sample Excel-driven UI test; <see cref="ExcelDataAttribute"/> explains the names.</summary>
[Category("SampleWeb")]
public sealed class TS_T1_SAMPLE_WEB_HOME_001_VerifyHomePageIsDisplayed : WebBaseTest
{
    private readonly ExampleHomePage _exampleHomePage = new();

    [ExcelData, RetryFailed]
    public void TC_T1_SAMPLE_WEB_HOME_001_VerifyHomePageIsDisplayed(IReadOnlyDictionary<string, string> data)
    {
        LoadUrl(BaseUrl);
        _exampleHomePage.VerifyPageTitle(data["expectedTitle"]);
        _exampleHomePage.VerifyHeadingText(data["expectedHeading"]);
    }
}
