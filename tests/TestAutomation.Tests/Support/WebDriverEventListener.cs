using OpenQA.Selenium.Support.Events;
using TestAutomation.Core.Drivers;
using TestAutomation.Core.Helpers;

namespace TestAutomation.Tests.Support;

/// <summary>Example listener: logs navigation and clicks at debug level (<c>logLevel=Debug</c>).</summary>
public sealed class WebDriverEventListener : IWebDriverListener
{
    private static readonly LogHelper Logger = LogHelper.For<WebDriverEventListener>();

    public void Attach(EventFiringWebDriver driver)
    {
        driver.Navigating += (_, e) => Logger.Debug("Navigating to {Url:l}", e.Url);
        driver.ElementClicking += (_, e) => Logger.Debug("Clicking <{Tag:l}>", e.Element.TagName);
    }
}
