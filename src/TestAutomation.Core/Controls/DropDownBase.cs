using OpenQA.Selenium;
using TestAutomation.Core.Helpers;
using TestAutomation.Core.Pages;

namespace TestAutomation.Core.Controls;

/// <summary>A custom drop-down list: click to open, then click an option.</summary>
public class DropDownBase : BasePage
{
    private readonly string _optionXpath;

    /// <param name="driver">The browser session.</param>
    /// <param name="optionXpath">XPath of an option with <c>{0}</c> for its quoted text, e.g. <c>//li[text()={0}]</c>.</param>
    public DropDownBase(WebDriver driver, string optionXpath)
    {
        Driver = driver;
        _optionXpath = optionXpath;
    }

    public void SelectOption(IWebElement dropDown, string option)
    {
        ClickOnVisibleElement(dropDown);
        IWebElement element = WaitForElementPresent(string.Format(_optionXpath, StringUtils.XpathExpression(option)));
        ScrollToElementByJavaScript(element);
        ClickOnVisibleElement(element);
    }
}
