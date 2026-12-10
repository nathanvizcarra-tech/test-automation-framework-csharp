using System.Collections.ObjectModel;
using System.Drawing;
using NUnit.Framework;
using OpenQA.Selenium;
using TestAutomation.Core.Helpers;
using TestAutomation.Core.Pages;
using TestAutomation.Core.Testing;

namespace TestAutomation.Tests.TestCases.Unit;

/// <summary>The parts of the framework that work without a browser or device.</summary>
[Category("Unit")]
public sealed class FrameworkTest
{
    [Test]
    public void TestCaseIdIsTakenFromTheMethodName() =>
        Assert.That(ExcelDataAttribute.GetTestCaseId("TC_T1_SAMPLE_WEB_HOME_001_VerifyHomePageIsDisplayed"),
            Is.EqualTo("SAMPLE_WEB_HOME_001"));

    [TestCase("", new[] { 1, 2, 3, 4, 5 })]
    [TestCase("2", new[] { 2 })]
    [TestCase("1, 3", new[] { 1, 3 })]
    [TestCase("2-4", new[] { 2, 3, 4 })]
    [TestCase("1,3-5", new[] { 1, 3, 4, 5 })]
    public void SpecificRowsAreParsed(string text, int[] expected) =>
        Assert.That(ExcelDataAttribute.ParseRows(text, 5), Is.EqualTo(expected));

    [Test]
    public void SpecificRowsOutsideTheSheetAreRejected() =>
        Assert.That(() => ExcelDataAttribute.ParseRows("6", 5), Throws.ArgumentException);

    [Test]
    public void MissingSettingsAreNamed() =>
        Assert.That(() => ParameterHelper.GetRequired("NO_SUCH_KEY"),
            Throws.TypeOf<KeyNotFoundException>().With.Message.Contains("NO_SUCH_KEY"));

    [Test]
    public void ProfileIsMergedOverDefaults()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(ParameterHelper.Get("websiteLanguage"), Is.EqualTo("en-US"), "From appsettings.json");
            Assert.That(ParameterHelper.Get("BASE_URL"), Does.StartWith("https://"), "From the profile");
        }
    }

    [Test]
    public void PageElementsAreLookedUpWhenUsed()
    {
        var context = new EmptyContext();
        var page = new PlatformPage();
        PageFactory.InitElements(context, page, "Android");
        Assert.That(context.Lookups, Is.Empty, "Initialising a page looks nothing up");

        Assert.That(() => page.Title.Text, Throws.TypeOf<NoSuchElementException>());
        Assert.That(page.Items, Is.Empty);
        Assert.That(context.Lookups, Is.EqualTo(new[] { By.XPath("//android"), By.CssSelector("li") }));
    }

    [TestCase(SwipeDirection.Up, 50, 180, 50, 20)]
    [TestCase(SwipeDirection.Down, 50, 20, 50, 180)]
    [TestCase(SwipeDirection.Left, 90, 100, 10, 100)]
    [TestCase(SwipeDirection.Right, 10, 100, 90, 100)]
    public void SwipesFollowTheFinger(SwipeDirection direction, int startX, int startY, int endX, int endY) =>
        Assert.That(NativeBasePage.GetSwipePoints(new Rectangle(0, 0, 100, 200), direction, 0.1),
            Is.EqualTo((new Point(startX, startY), new Point(endX, endY))));

    private sealed class PlatformPage
    {
        [FindBy(XPath = "//ios", Platform = "iOS")]
        [FindBy(XPath = "//android", Platform = "Android")]
        public IWebElement Title { get; set; } = null!;

        [FindBy(Css = "li")]
        public IReadOnlyList<IWebElement> Items { get; set; } = null!;
    }

    private sealed class EmptyContext : ISearchContext
    {
        public List<By> Lookups { get; } = [];

        public IWebElement FindElement(By by)
        {
            Lookups.Add(by);
            throw new NoSuchElementException();
        }

        public ReadOnlyCollection<IWebElement> FindElements(By by)
        {
            Lookups.Add(by);
            return ReadOnlyCollection<IWebElement>.Empty;
        }
    }
}
