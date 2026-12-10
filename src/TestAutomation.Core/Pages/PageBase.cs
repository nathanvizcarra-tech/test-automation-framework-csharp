using System.Globalization;
using OpenQA.Selenium;
using OpenQA.Selenium.Interactions;
using OpenQA.Selenium.Support.UI;
using TestAutomation.Core.Helpers;

namespace TestAutomation.Core.Pages;

/// <summary>
/// Waits and simple actions shared by web and native pages. Timeouts are in seconds; text arguments called
/// <c>xpath</c> are XPath expressions. <c>WaitFor…</c> methods throw <see cref="WebDriverTimeoutException"/> when
/// time runs out, <c>Is…</c> methods return false.
/// </summary>
public abstract class PageBase
{
    public const int SmallTimeout = 3;
    public const int MediumTimeout = 15;
    public const int DefaultTimeout = 60;

    private WebDriver? _driver;

    protected PageBase() => Logger = LogHelper.For(GetType());

    protected LogHelper Logger { get; }

    protected WebDriver Driver
    {
        get => _driver ?? throw new InvalidOperationException(
            $"{GetType().Name} has no driver yet: declare it as a field of the test class, or call Init first");
        set => _driver = value;
    }

    /// <summary>Texts of the app in the language under test, for <see cref="ProcessParameter"/>.</summary>
    public IReadOnlyDictionary<string, string> Translations { get; set; } = new Dictionary<string, string>();

    public string PlatformName => Driver.Capabilities.GetCapability("platformName")?.ToString() ?? "";

    public virtual bool IsIos => PlatformName.Equals(Constants.IOS, StringComparison.OrdinalIgnoreCase);

    public bool IsAndroid => PlatformName.Equals(Constants.Android, StringComparison.OrdinalIgnoreCase);

    // ---- Waiting ----

    protected T WaitFor<T>(Func<IWebDriver, T?> condition, int timeout = DefaultTimeout, int pollingMs = 500) =>
        new WebDriverWait(new SystemClock(), Driver, TimeSpan.FromSeconds(timeout), TimeSpan.FromMilliseconds(pollingMs))
            .Until(condition)!;

    public void WaitForPageLoaded(int timeout = DefaultTimeout)
    {
        try
        {
            WaitFor(_ => "complete".Equals(Driver.ExecuteScript("return document.readyState")), timeout);
        }
        catch (WebDriverException e) when (e.Message.Contains("target frame detached"))
        {
            Logger.Debug("The frame was replaced while the page was loading");
        }
    }

    public IWebElement WaitForElementPresent(By locator, int timeout = DefaultTimeout) =>
        WaitFor(ExpectedConditions.ElementExists(locator), timeout);

    public IWebElement WaitForElementPresent(string xpath, int timeout = DefaultTimeout) =>
        WaitForElementPresent(By.XPath(xpath), timeout);

    public IReadOnlyList<IWebElement> WaitForAllElementsPresent(By locator, int timeout = DefaultTimeout) =>
        WaitFor(ExpectedConditions.AllElementsExist(locator), timeout);

    public IReadOnlyList<IWebElement> WaitForAllElementsPresent(string xpath, int timeout = DefaultTimeout) =>
        WaitForAllElementsPresent(By.XPath(xpath), timeout);

    public void WaitForNumberOfElementsToBe(By locator, int number, int timeout = DefaultTimeout) =>
        WaitFor(driver => driver.FindElements(locator).Count == number, timeout);

    public IWebElement WaitForElementVisible(IWebElement element, int timeout = DefaultTimeout) =>
        WaitFor(ExpectedConditions.ElementIsVisible(element), timeout);

    public IWebElement WaitForElementVisible(By locator, int timeout = DefaultTimeout) =>
        WaitFor(ExpectedConditions.ElementIsVisible(locator), timeout);

    public IWebElement WaitForElementVisible(string xpath, int timeout = DefaultTimeout) =>
        WaitForElementVisible(By.XPath(xpath), timeout);

    public IReadOnlyList<IWebElement> WaitForAllElementsVisible(
        IReadOnlyList<IWebElement> elements, int timeout = DefaultTimeout) =>
        WaitFor(ExpectedConditions.AllElementsAreVisible(() => elements), timeout);

    public IReadOnlyList<IWebElement> WaitForAllElementsVisible(By locator, int timeout = DefaultTimeout) =>
        WaitFor(ExpectedConditions.AllElementsAreVisible(() => Driver.FindElements(locator)), timeout);

    public void WaitForAllElementsInvisible(IReadOnlyList<IWebElement> elements, int timeout = DefaultTimeout) =>
        WaitFor(driver => elements.All(element => ExpectedConditions.ElementIsInvisible(_ => element)(driver)), timeout);

    public void WaitForElementInvisible(IWebElement element, int timeout = DefaultTimeout) =>
        WaitFor(ExpectedConditions.ElementIsInvisible(_ => element), timeout);

    public void WaitForElementInvisible(By locator, int timeout = DefaultTimeout) =>
        WaitFor(ExpectedConditions.ElementIsInvisible(driver => driver.FindElement(locator)), timeout);

    public IWebElement WaitForElementClickable(IWebElement element, int timeout = DefaultTimeout) =>
        WaitFor(ExpectedConditions.ElementIsClickable(element), timeout);

    public IWebElement WaitForElementClickable(string xpath, int timeout = DefaultTimeout) =>
        WaitForElementClickable(WaitForElementVisible(xpath, timeout), timeout);

    public IWebElement WaitForNestedElementPresent(IWebElement parent, By locator, int timeout = DefaultTimeout) =>
        WaitForNestedElementsPresent(parent, locator, timeout)[0];

    public IReadOnlyList<IWebElement> WaitForNestedElementsPresent(
        IWebElement parent, By locator, int timeout = DefaultTimeout) =>
        WaitFor(_ => parent.FindElements(locator) is { Count: > 0 } found ? found : null, timeout);

    public IReadOnlyList<IWebElement> WaitForNestedElementsVisible(
        IWebElement parent, By locator, int timeout = DefaultTimeout) =>
        WaitFor(ExpectedConditions.AllElementsAreVisible(() => parent.FindElements(locator)), timeout);

    public void WaitForElementAttributeContains(
        IWebElement element, string attribute, string value, int timeout = DefaultTimeout) =>
        WaitFor(ExpectedConditions.AttributeMatches(_ => element, attribute, actual => actual.Contains(value)), timeout);

    public void WaitForElementAttributeContains(By locator, string attribute, string value, int timeout = DefaultTimeout) =>
        WaitFor(ExpectedConditions.AttributeMatches(
            driver => driver.FindElement(locator), attribute, actual => actual.Contains(value)), timeout);

    public void WaitForElementAttributeNotContains(
        IWebElement element, string attribute, string value, int timeout = DefaultTimeout) =>
        WaitFor(ExpectedConditions.AttributeMatches(_ => element, attribute, actual => !actual.Contains(value)), timeout);

    public void WaitForElementAttributeToBe(
        IWebElement element, string attribute, string value, int timeout = DefaultTimeout) =>
        WaitFor(ExpectedConditions.AttributeMatches(_ => element, attribute, actual => actual == value), timeout);

    public bool IsElementAttributeContains(
        IWebElement element, string attribute, string value, int timeout = DefaultTimeout) =>
        Succeeds(() => WaitForElementAttributeContains(element, attribute, value, timeout));

    /// <summary>Waits until the element can be used again after the page replaced it.</summary>
    public void WaitForElementNotStale(IWebElement element, int timeout = DefaultTimeout) =>
        WaitFor(driver => !ExpectedConditions.ElementIsStale(element)(driver), timeout);

    public bool WaitForElementIsStale(IWebElement element, int timeout = DefaultTimeout) =>
        Succeeds(() => WaitFor(ExpectedConditions.ElementIsStale(element), timeout));

    // ---- State ----

    public virtual bool IsVisible(IWebElement element, int timeout = DefaultTimeout) =>
        Succeeds(() => WaitForElementVisible(element, timeout));

    public bool IsVisible(By locator, int timeout = DefaultTimeout) =>
        Succeeds(() => WaitForElementVisible(locator, timeout));

    public bool IsVisible(string xpath, int timeout = DefaultTimeout) => IsVisible(By.XPath(xpath), timeout);

    public bool IsInvisible(IWebElement element, int timeout = DefaultTimeout) =>
        Succeeds(() => WaitForElementInvisible(element, timeout));

    public bool IsInvisible(By locator, int timeout = DefaultTimeout) =>
        Succeeds(() => WaitForElementInvisible(locator, timeout));

    public bool IsInvisible(string xpath, int timeout = DefaultTimeout) => IsInvisible(By.XPath(xpath), timeout);

    public bool IsElementPresent(By locator, int timeout = DefaultTimeout) =>
        Succeeds(() => WaitForElementPresent(locator, timeout));

    public bool IsElementPresent(string xpath, int timeout = DefaultTimeout) =>
        IsElementPresent(By.XPath(xpath), timeout);

    public bool IsElementClickable(IWebElement element, int timeout = MediumTimeout) =>
        Succeeds(() => WaitForElementClickable(element, timeout));

    public bool IsNestedElementVisible(IWebElement parent, By locator, int timeout = DefaultTimeout) =>
        Succeeds(() => WaitForNestedElementsVisible(parent, locator, timeout));

    public bool IsNestedElementPresent(IWebElement parent, By locator, int timeout = DefaultTimeout) =>
        Succeeds(() => WaitForNestedElementsPresent(parent, locator, timeout));

    // ---- Actions ----

    public void ClickUsingActions(IWebElement element)
    {
        WaitForElementClickable(element);
        new Actions(Driver).MoveToElement(element).Click().Perform();
    }

    public void SelectOptionByLabel(IWebElement element, string label) => new SelectElement(element).SelectByText(label);

    public void SelectOptionByValue(IWebElement element, string value) => new SelectElement(element).SelectByValue(value);

    /// <param name="element">The <c>select</c> element.</param>
    /// <param name="index">Position in the list, starting at 1.</param>
    public void SelectOptionByIndex(IWebElement element, int index) => new SelectElement(element).SelectByIndex(index - 1);

    public List<string> GetTextFromListElements(IEnumerable<IWebElement> elements) =>
        [.. elements.Select(element => element.Text.Trim())];

    public List<string> GetTextFromListElements(By locator) => GetTextFromListElements(Driver.FindElements(locator));

    // ---- Translations ----

    /// <summary>Replaces each <c>{trans_key:name}</c> in the text with its translation.</summary>
    public string ProcessParameter(string input) => StringUtils.ProcessParameter(input, Translations);

    public string ProcessParameterWithUpperCaseValue(string input) =>
        StringUtils.ProcessParameter(input, Translations, value => value.ToUpper(CultureInfo.InvariantCulture));

    /// <summary>The translation of each key.</summary>
    public List<string> ProcessListParameters(IEnumerable<string> keys) =>
        [.. keys.Select(key => ProcessParameter($"{{trans_key:{key}}}"))];

    /// <summary>Runs a wait and tells whether it ended well instead of throwing.</summary>
    protected static bool Succeeds(Action wait)
    {
        try
        {
            wait();
            return true;
        }
        catch (Exception e) when (e is WebDriverTimeoutException or NotFoundException or StaleElementReferenceException)
        {
            return false;
        }
    }
}
