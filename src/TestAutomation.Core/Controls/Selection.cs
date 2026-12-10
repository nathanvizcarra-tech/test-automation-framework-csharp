using OpenQA.Selenium;
using TestAutomation.Core.Helpers;

namespace TestAutomation.Core.Controls;

/// <summary>Lists built from a control followed by a <c>ul</c>. For real <c>select</c> elements use the base pages.</summary>
public sealed class Selection(WebDriver driver)
{
    public void SelectSpanByText(IWebElement control, string text)
    {
        control.Click();
        FindOption(control, "span", text).Click();
    }

    public void SelectLinkByText(IWebElement control, string text)
    {
        control.Click();
        FindOption(control, "a", text).Click();
    }

    /// <summary>Selects an option without opening the list.</summary>
    public void SelectLinkByTextWithJavaScript(IWebElement control, string text) =>
        driver.ExecuteScript("arguments[0].click();", FindOption(control, "a", text));

    private static IWebElement FindOption(IWebElement control, string tag, string text) =>
        control.FindElement(By.XPath($"./following-sibling::ul/descendant::{tag}[text()={StringUtils.XpathExpression(text)}]"));
}
