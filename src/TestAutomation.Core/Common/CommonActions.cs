using OpenQA.Selenium;

namespace TestAutomation.Core.Common;

public static class CommonActions
{
    /// <summary>Fixed pause. Prefer the explicit waits of the base pages.</summary>
    public static void HoldOn(int seconds) => Thread.Sleep(TimeSpan.FromSeconds(seconds));

    public static void HoldOnMs(int milliseconds) => Thread.Sleep(milliseconds);

    public static string GetExecutedBrowser(WebDriver driver) =>
        driver.Capabilities.GetCapability("browserName")?.ToString()?.ToLowerInvariant() ?? "";
}
