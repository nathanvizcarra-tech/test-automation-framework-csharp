using NUnit.Framework;
using OpenQA.Selenium;
using TestAutomation.Core.Pages;

namespace TestAutomation.Tests.PageObjects.Sample;

/// <summary>Sample page object. Replace the locators and methods with those of your own application.</summary>
public sealed class ExampleHomePage : BasePage
{
    [FindBy(Css = "h1")]
    private IWebElement LblHeading { get; set; } = null!;

    public void VerifyPageTitle(string expectedTitle)
    {
        WaitForPageLoaded();
        Assert.That(Driver.Title, Is.EqualTo(expectedTitle), "Page title is not correct");
    }

    public void VerifyHeadingText(string expectedHeading) =>
        Assert.That(GetElementText(LblHeading), Is.EqualTo(expectedHeading), "Page heading is not correct");
}
