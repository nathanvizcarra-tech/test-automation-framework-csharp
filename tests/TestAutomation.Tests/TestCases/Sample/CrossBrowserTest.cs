using NUnit.Framework;
using TestAutomation.Core.Drivers;
using TestAutomation.Tests.PageObjects.Sample;

namespace TestAutomation.Tests.TestCases.Sample;

/// <summary>Example of running the same tests in several browsers at the same time.</summary>
[TestFixture(BrowserOptions.ChromeHeadless)]
[TestFixture(BrowserOptions.FirefoxHeadless)]
[Category("CrossBrowser")]
public sealed class CrossBrowserTest(string browserName) : WebBaseTest
{
    private readonly ExampleHomePage _exampleHomePage = new();

    protected override string BrowserName => browserName;

    [Test]
    public void HomePageIsDisplayed()
    {
        LoadUrl(BaseUrl);
        _exampleHomePage.VerifyPageTitle("The Internet");
    }
}
