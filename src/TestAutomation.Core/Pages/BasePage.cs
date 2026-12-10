using OpenQA.Selenium;

namespace TestAutomation.Core.Pages;

/// <summary>
/// Base class of page objects for desktop browsers. Declare a page as a field of a test class that extends
/// <see cref="Testing.BaseTest"/> and it is initialised before each test.
/// </summary>
public abstract class BasePage : AbstractBasePage
{
    /// <param name="driver">The browser session.</param>
    /// <param name="elements">
    /// Where to look up elements: the decorated driver, so that listeners hear about clicks. The session itself when null.
    /// </param>
    public void Init(WebDriver driver, ISearchContext? elements = null)
    {
        Driver = driver;
        PageFactory.InitElements(elements ?? driver, this);
    }
}
