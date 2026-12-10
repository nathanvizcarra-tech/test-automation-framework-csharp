using OpenQA.Selenium.Support.Events;

namespace TestAutomation.Core.Drivers;

/// <summary>Subscribes to the events (navigation, clicks, ...) of every browser session the pool starts.</summary>
public interface IWebDriverListener
{
    void Attach(EventFiringWebDriver driver);
}
