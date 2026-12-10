using OpenQA.Selenium;
using TestAutomation.Core.Pages;

namespace TestAutomation.Tests.PageObjects.Demo;

/// <summary>
/// https://the-internet.herokuapp.com/dynamic_loading/1 and /2: content appears a few seconds after clicking Start.
/// Shows explicit waits instead of fixed pauses.
/// </summary>
public sealed class DynamicLoadingPage : BasePage
{
    [FindBy(Css = "#start button")]
    private IWebElement BtnStart { get; set; } = null!;

    [FindBy(Id = "finish")]
    private IWebElement LblFinish { get; set; } = null!;

    public DynamicLoadingPage Start()
    {
        ClickOnElement(BtnStart);
        return this;
    }

    public string WaitForResultText() => WaitForElementVisible(LblFinish, MediumTimeout).Text.Trim();
}
