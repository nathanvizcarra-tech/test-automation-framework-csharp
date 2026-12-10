using OpenQA.Selenium;

namespace TestAutomation.Core.Pages;

/// <summary>Conditions for <see cref="PageBase.WaitFor{T}"/>; Selenium for .NET no longer ships its own.</summary>
public static class ExpectedConditions
{
    public static Func<IWebDriver, IWebElement?> ElementExists(By locator) =>
        driver => driver.FindElements(locator).FirstOrDefault();

    public static Func<IWebDriver, IReadOnlyList<IWebElement>?> AllElementsExist(By locator) =>
        driver => driver.FindElements(locator) is { Count: > 0 } found ? found : null;

    public static Func<IWebDriver, IWebElement?> ElementIsVisible(By locator) =>
        driver => IfVisible(() => driver.FindElement(locator));

    public static Func<IWebDriver, IWebElement?> ElementIsVisible(IWebElement element) => _ => IfVisible(() => element);

    public static Func<IWebDriver, IReadOnlyList<IWebElement>?> AllElementsAreVisible(Func<IReadOnlyList<IWebElement>> find) =>
        _ =>
        {
            try
            {
                IReadOnlyList<IWebElement> elements = find();
                return elements.Count > 0 && elements.All(element => element.Displayed) ? elements : null;
            }
            catch (StaleElementReferenceException)
            {
                return null;
            }
        };

    public static Func<IWebDriver, IWebElement?> ElementIsClickable(IWebElement element) =>
        _ => IfVisible(() => element) is { Enabled: true } clickable ? clickable : null;

    /// <summary>True when the element is hidden or gone.</summary>
    public static Func<IWebDriver, bool> ElementIsInvisible(Func<IWebDriver, IWebElement> find) =>
        driver => IsGone(() => !find(driver).Displayed);

    public static Func<IWebDriver, bool> ElementIsStale(IWebElement element) =>
        driver => IsGone(() =>
        {
            _ = element.Enabled; // throws when the element is gone
            return false;
        });

    /// <summary>The attribute, or else the CSS property of that name, satisfies the test.</summary>
    public static Func<IWebDriver, bool> AttributeMatches(
        Func<IWebDriver, IWebElement> find, string attribute, Predicate<string> matches) =>
        driver =>
        {
            try
            {
                return matches(AttributeOrCss(find(driver), attribute));
            }
            catch (StaleElementReferenceException)
            {
                return false;
            }
        };

    public static Func<IWebDriver, IAlert?> AlertIsPresent() =>
        driver =>
        {
            try
            {
                return driver.SwitchTo().Alert();
            }
            catch (NoAlertPresentException)
            {
                return null;
            }
        };

    private static string AttributeOrCss(IWebElement element, string name) =>
        element.GetAttribute(name) is { Length: > 0 } value ? value : element.GetCssValue(name) ?? "";

    private static IWebElement? IfVisible(Func<IWebElement> find)
    {
        try
        {
            IWebElement element = find();
            return element.Displayed ? element : null;
        }
        catch (StaleElementReferenceException)
        {
            return null;
        }
    }

    private static bool IsGone(Func<bool> check)
    {
        try
        {
            return check();
        }
        catch (Exception e) when (e is NoSuchElementException or StaleElementReferenceException)
        {
            return true;
        }
    }
}
