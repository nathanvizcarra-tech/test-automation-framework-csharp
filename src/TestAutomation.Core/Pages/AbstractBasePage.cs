using System.Collections.ObjectModel;
using NUnit.Framework;
using OpenQA.Selenium;
using OpenQA.Selenium.Interactions;
using OpenQA.Selenium.Support.UI;
using TestAutomation.Core.Common;
using TestAutomation.Core.Helpers;

namespace TestAutomation.Core.Pages;

/// <summary>Everything a web page object can do in a desktop or mobile browser.</summary>
public abstract class AbstractBasePage : PageBase
{
    private const string InnerText = "innerText";
    private const string ClearButtonXpath = "//div[contains(@class, 'search__clear') or contains(@class, 'input__clear')]";

    // ---- Browser ----

    public string BrowserName => CommonActions.GetExecutedBrowser(Driver);
    public bool IsSafariBrowser => BrowserName.Contains("safari");
    public bool IsChromeBrowser => BrowserName.Contains("chrome");
    public bool IsFirefoxBrowser => BrowserName.Contains("firefox");
    public string CurrentUrl => Driver.Url;

    public void SetWindowSize(int width, int height) => Driver.Manage().Window.Size = new System.Drawing.Size(width, height);

    public string? GetLocalStorageByKey(string key) =>
        Driver.ExecuteScript("return window.localStorage.getItem(arguments[0]);", key) as string;

    public object? GetLocalStorage() => Driver.ExecuteScript("return window.localStorage;");

    public string GetUrlOriginByJs() => (string)Driver.ExecuteScript("return window.location.origin")!;

    // ---- Navigation ----

    public void NavigateToUrl(string url) => Driver.Navigate().GoToUrl(url);

    public void NavigateBack()
    {
        if (IsFirefoxBrowser)
        {
            NavigateBackFirefox();
        }
        else
        {
            Driver.Navigate().Back();
        }
        WaitForPageLoaded();
    }

    public void NavigateForward()
    {
        Driver.Navigate().Forward();
        WaitForPageLoaded();
    }

    /// <summary>Waits until the decoded URL contains the text.</summary>
    public void WaitForUrlContains(string url, int timeout = DefaultTimeout, int pollingMs = 500)
    {
        try
        {
            WaitFor(driver => Uri.UnescapeDataString(driver.Url).Contains(url), timeout, pollingMs);
        }
        catch (WebDriverTimeoutException e)
        {
            throw new WebDriverTimeoutException($"The URL is still '{Driver.Url}'; expected it to contain '{url}'", e);
        }
    }

    /// <summary>Like <see cref="WaitForUrlContains"/>, but looks often enough to see short-lived redirects.</summary>
    public void WaitForUrlRedirectsContains(string url) => WaitForUrlContains(url, pollingMs: 50);

    public void WaitForUrlChange(string url, int timeout = DefaultTimeout) => WaitFor(driver => driver.Url != url, timeout);

    /// <summary>True when the URL answers HTTP 200 to OPTIONS or GET.</summary>
    public bool IsLinkActive(string url) => HttpHelper.IsLinkActive(url, "OPTIONS") || HttpHelper.IsLinkActive(url, "GET");

    // ---- Waiting ----

    /// <summary>Fixed pause for animations that leave nothing to wait for.</summary>
    public void WaitForBrowserUpdateView(int seconds = Constants.Timeout2S) => CommonActions.HoldOn(seconds);

    public void WaitForJQueryToLoad(int timeout = DefaultTimeout) =>
        WaitFor(_ => true.Equals(Driver.ExecuteScript("return !!window.jQuery && window.jQuery.active == 0")), timeout);

    public void WaitForWindowTitle(string title, int timeout = DefaultTimeout) =>
        WaitFor(driver => driver.Title.Contains(title), timeout);

    public IWebElement WaitForOneOfElementsVisible(By locator, int timeout = DefaultTimeout) =>
        WaitFor(driver => driver.FindElements(locator).FirstOrDefault(element => element.Displayed), timeout);

    /// <summary>For loading icons: gives the element two seconds to appear, then waits until it is gone.</summary>
    public void WaitForElementVisibleThenInvisible(By locator, int timeout = DefaultTimeout)
    {
        IsVisible(locator, Constants.Timeout2S);
        WaitForElementInvisible(locator, timeout);
    }

    /// <summary>Waits until the loading icon inside the element is gone.</summary>
    public void WaitForElementLoaded(string xpath, int timeout = DefaultTimeout) =>
        WaitForElementVisibleThenInvisible(By.XPath($"{xpath}//*[contains(@class, 'loading')]"), timeout);

    public void WaitForElementIsDisabled(IWebElement element, int timeout = DefaultTimeout) =>
        WaitFor(_ => !element.Enabled, timeout);

    /// <summary>Waits until the element has neither a <c>disabled</c> attribute nor a <c>…disabled…</c> class.</summary>
    public void WaitForElementIsEnabled(IWebElement element, int timeout = Constants.Timeout30S) =>
        WaitFor(_ => HasNoDisabledMarker(element), timeout);

    public void WaitForElementIsEnabled(string xpath, int timeout = Constants.Timeout30S) =>
        WaitForElementIsEnabled(WaitForElementVisible(xpath, timeout), timeout);

    public void WaitForElementHasText(IWebElement element, int timeout = DefaultTimeout) =>
        WaitFor(_ => TextsOf(element).Any(text => text.Length > 0), timeout);

    public void WaitForTextToBePresentInElement(IWebElement element, string text, int timeout = DefaultTimeout) =>
        WaitFor(_ => element.Displayed && TextsOf(element).Any(actual => actual.Contains(text)), timeout);

    public void WaitForNormalizedSpaceTextToBePresent(IWebElement element, string text, int timeout = DefaultTimeout) =>
        WaitFor(_ => element.Displayed
                     && StringUtils.NormalizeSpace(element.Text).Contains(StringUtils.NormalizeSpace(text)), timeout);

    public void WaitForTextToBePresentInElements(
        IReadOnlyList<IWebElement> elements, string text, int timeout = DefaultTimeout) =>
        WaitFor(_ => elements.Any(element => StringUtils.NormalizeSpace(element.Text).Contains(text)), timeout);

    // ---- State ----

    public bool IsEnabled(IWebElement element, int timeout = DefaultTimeout) =>
        IsVisible(element, timeout) && HasNoDisabledMarker(element);

    public bool IsEnabled(string xpath, int timeout = DefaultTimeout) =>
        IsEnabled(WaitForElementVisible(xpath, timeout), timeout);

    public bool IsTextNotDisplayedOnPage(string text) => Driver.FindElements(ByText(text)).Count == 0;

    // ---- Clicking ----

    /// <summary>
    /// Waits until the element is clickable and clicks it. Tries again when the page replaces the element, and
    /// clicks by script when something covers it or the browser is Safari.
    /// </summary>
    public void ClickOnElement(IWebElement element, int timeout = MediumTimeout)
    {
        const int attempts = 4;
        for (int attempt = 1; ; attempt++)
        {
            try
            {
                IWebElement clickable = WaitForElementClickable(element, timeout);
                if (IsSafariBrowser)
                {
                    ClickWithJavascript(clickable);
                }
                else
                {
                    clickable.Click();
                }
                return;
            }
            catch (StaleElementReferenceException) when (attempt < attempts)
            {
                Logger.Debug("{Element} was replaced; clicking again", element);
            }
            catch (ElementClickInterceptedException)
            {
                ClickWithJavascript(element);
                return;
            }
        }
    }

    public void ClickOnElement(string xpath, int timeout = MediumTimeout) =>
        ClickOnElement(WaitForElementPresent(xpath), timeout);

    public void ClickOnVisibleElement(IWebElement element, int timeout = DefaultTimeout) =>
        ClickOnElement(WaitForElementVisible(element, timeout));

    public void ClickWithJavascript(IWebElement element) =>
        Driver.ExecuteScript("arguments[0].focus(); arguments[0].click();", element);

    public void ClickOnVisibleElementJs(IWebElement element, int timeout = MediumTimeout) =>
        ClickWithJavascript(WaitForElementClickable(element, timeout));

    public void ClickUsingActionsAtOffset(IWebElement element, int xOffset, int yOffset)
    {
        WaitForElementClickable(element);
        new Actions(Driver).MoveToElement(element, xOffset, yOffset).Click().Perform();
    }

    /// <summary>Scrolls to the element and clicks it; false when that is not possible.</summary>
    public bool ClickElementByXPath(string xpath)
    {
        try
        {
            IWebElement element = WaitForElementPresent(xpath, Constants.Timeout5S);
            ScrollToElementByJavaScript(element);
            ClickOnElement(element);
            return true;
        }
        catch (WebDriverException e)
        {
            Logger.Info("Could not click {XPath:l}: {Error:l}", xpath, e.Message);
            return false;
        }
    }

    public void SelectRandomElement(IReadOnlyList<IWebElement> options)
    {
        IWebElement option = options[NumberUtils.GetRandomNumberInRange(0, options.Count - 1)];
        Logger.Info("Randomly selected '{Text:l}'", GetElementText(option));
        ClickOnElement(option);
    }

    // ---- Mouse, keyboard and scrolling ----

    public void HoverElement(IWebElement element) => new Actions(Driver).MoveToElement(element).Perform();

    public void DragAndDropElement(IWebElement from, IWebElement to) => new Actions(Driver).DragAndDrop(from, to).Perform();

    /// <param name="key">One of the constants in <see cref="Keys"/>.</param>
    public void PressKey(string key) => new Actions(Driver).SendKeys(key).Perform();

    public void PressTabKey() => PressKey(Keys.Tab);

    public void PressEscKey() => PressKey(Keys.Escape);

    public void ScrollToTop() => Driver.ExecuteScript("window.scrollTo(0, 0)");

    public void ScrollToBottom() => Driver.ExecuteScript("window.scrollTo(0, document.body.scrollHeight)");

    public void ScrollToElement(IWebElement element)
    {
        ScrollToElementByJavaScript(element);
        HoverElement(element);
    }

    public void ScrollToElementByJavaScript(IWebElement element) =>
        Driver.ExecuteScript("arguments[0].scrollIntoView(true);", element);

    public void ScrollToElementByAction(IWebElement element) => new Actions(Driver).ScrollToElement(element).Perform();

    // ---- Typing ----

    /// <summary>Replaces the text of an input.</summary>
    public virtual void SendKeys(IWebElement element, string text, int timeout = DefaultTimeout)
    {
        WaitForElementClickable(element, timeout).Clear();
        element.SendKeys(text);
    }

    public void SendKeys(string xpath, string text, int timeout = DefaultTimeout) =>
        SendKeys(WaitForElementVisible(xpath, timeout), text, timeout);

    public void SendKeysByAction(IWebElement element, string text)
    {
        element.Clear();
        new Actions(Driver).Click(element).Pause(TimeSpan.FromSeconds(1)).SendKeys(text).Perform();
    }

    /// <summary>For inputs that ignore <see cref="IWebElement.Clear"/>.</summary>
    public void ClearByBackspace(IWebElement element)
    {
        int length = GetInputValue(element).Length;
        for (int i = 0; i < length; i++)
        {
            element.SendKeys(Keys.Backspace + Keys.Delete);
        }
    }

    public void ClickOnInputThenPressTab(IWebElement element)
    {
        WaitForElementVisible(element).Click();
        PressTabKey();
    }

    // ---- Reading ----

    public string GetElementText(IWebElement element, int timeout = Constants.Timeout20S) =>
        WaitForElementVisible(element, timeout).Text.Trim();

    public string GetElementText(string xpath, int timeout = Constants.Timeout20S) =>
        WaitForElementVisible(xpath, timeout).Text.Trim();

    public string GetInputValue(IWebElement element, int timeout = Constants.Timeout20S) =>
        WaitForElementVisible(element, timeout).GetAttribute(Constants.ElementValue) ?? "";

    public List<string> GetInnerTextFromListElements(IEnumerable<IWebElement> elements) =>
        [.. elements.Select(element => (element.GetAttribute(InnerText) ?? "").Trim())];

    public string ExtractTextBetweenDelimiters(string open, string close, IWebElement element) =>
        (StringUtils.SubstringBetween(GetElementText(element), open, close) ?? "").Trim();

    public IWebElement ElementWithExpectedText(string text) => WaitForElementVisible(ByText(text));

    /// <summary>Like <see cref="ElementWithExpectedText"/>, ignoring extra and non-breaking spaces.</summary>
    public IWebElement GetElementByExpectedNormalizedText(string text) => WaitForElementVisible(ByNormalizedText("*", text));

    public IWebElement GetElementByLinkText(string text) => WaitForElementVisible(ByNormalizedText("a", text));

    // ---- Drop-down lists ----

    public IWebElement GetFirstSelectedOption(IWebElement element) => new SelectElement(element).SelectedOption;

    public int GetNumberOfSelectedOptions(IWebElement element) => new SelectElement(element).AllSelectedOptions.Count;

    public IList<IWebElement> GetAllOptionsOfSelect(IWebElement element) => new SelectElement(element).Options;

    /// <summary>Custom combo box whose options are listed in <c>ul.…select__options</c>.</summary>
    public void SelectComboBox(IWebElement comboBox, string option)
    {
        WaitForElementVisible(comboBox, Constants.Timeout20S).Click();
        ClickOnElement($"//ul[contains(@class, 'select__options')]//*[normalize-space(.)={StringUtils.XpathExpression(option)}]");
    }

    public void SelectComboBox(string xpath, string option) =>
        SelectComboBox(WaitForElementPresent(xpath, Constants.Timeout20S), option);

    public void SelectComboBoxWhenEnabled(string xpath, string option)
    {
        WaitForElementIsEnabled(xpath);
        SelectComboBox(xpath, option);
    }

    /// <summary>Custom searchable list; clears the current choice first.</summary>
    public void SelectDropdownList(string xpath, string option)
    {
        ClickClearDropDownList(xpath);
        WaitForElementVisible(xpath, Constants.Timeout20S).Click();
        ClickOnElement("//*[contains(@class, 'search-select')]//*[contains(@class, 'result-list')]"
                       + $"//*[text()={StringUtils.XpathExpression(option)}]");
    }

    public void EnterSearchKeyForDropdownList(string xpath, string key)
    {
        ClickOnElement(xpath);
        SendKeys(xpath, key);
    }

    public void ClickClearInputByXpath(string xpath) => ClickIfVisible($"{xpath}/../..{ClearButtonXpath}");

    public void ClickClearDropDownList(string xpath) => ClickIfVisible($"{xpath}/..{ClearButtonXpath}");

    // ---- Windows, tabs and frames ----

    public ReadOnlyCollection<string> GetWindowHandles() => Driver.WindowHandles;

    public string GetCurrentWindowHandle() => Driver.CurrentWindowHandle;

    public void WaitNumberOfWindows(int number, int timeout = DefaultTimeout) =>
        WaitFor(driver => driver.WindowHandles.Count == number, timeout);

    public bool IsNumberOfWindowsToBe(int number, int timeout = DefaultTimeout) =>
        Succeeds(() => WaitNumberOfWindows(number, timeout));

    /// <summary>Position of the current window, starting at 1.</summary>
    public virtual int GetCurrentWindowIndex() => Driver.WindowHandles.IndexOf(Driver.CurrentWindowHandle) + 1;

    /// <param name="index">Position of the window, starting at 1.</param>
    public virtual void SwitchToWindowIndex(int index) => SwitchToWindow(Driver.WindowHandles[index - 1]);

    public void SwitchToWindow(string handle) => Driver.SwitchTo().Window(handle);

    public void SwitchToFirstWindow() => SwitchToWindow(Driver.WindowHandles[0]);

    /// <summary>Switches to the newest window other than the current one.</summary>
    public virtual void SwitchToNextWindow()
    {
        string current = Driver.CurrentWindowHandle;
        SwitchToWindow(Driver.WindowHandles.Last(handle => handle != current));
    }

    /// <summary>Waits for a window that is not in the list yet and switches to it.</summary>
    public void SwitchToNewWindow(IReadOnlyCollection<string> existingHandles)
    {
        SwitchToWindow(WaitFor(driver => driver.WindowHandles.FirstOrDefault(handle => !existingHandles.Contains(handle))));
        WaitForPageLoaded();
    }

    public void SwitchToWindowTitle(string title) => SwitchToWindowWhere(driver => driver.Title == title, $"titled '{title}'");

    public void SwitchToWindowUrl(string url) => SwitchToWindowWhere(driver => driver.Url.Contains(url), $"at '{url}'");

    public virtual void OpenUrlInNewTab(string url)
    {
        Driver.SwitchTo().NewWindow(WindowType.Tab);
        NavigateToUrl(url);
        WaitForPageLoaded();
    }

    /// <summary>Closes the current tab and goes to the one before it.</summary>
    public virtual void CloseCurrentTab()
    {
        int previous = Math.Max(1, GetCurrentWindowIndex() - 1);
        Driver.Close();
        SwitchToWindowIndex(previous);
    }

    public void CloseOtherTabs()
    {
        string current = Driver.CurrentWindowHandle;
        foreach (string handle in Driver.WindowHandles.Where(handle => handle != current))
        {
            SwitchToWindow(handle);
            Driver.Close();
        }
        SwitchToWindow(current);
    }

    public void SwitchToFrame(IWebElement element)
    {
        WaitForElementVisible(element);
        Driver.SwitchTo().Frame(element);
    }

    public void SwitchToDefaultContent() => Driver.SwitchTo().DefaultContent();

    // ---- Alerts ----

    public IAlert WaitForAlert(int timeout = DefaultTimeout) => WaitFor(ExpectedConditions.AlertIsPresent(), timeout);

    /// <summary>Accepts the browser's alert if one appears in time.</summary>
    public void AcceptBrowserAlert(int timeout = DefaultTimeout) => HandleAlert(alert => alert.Accept(), timeout);

    /// <summary>Dismisses the browser's alert if one appears in time.</summary>
    public void DismissBrowserAlert(int timeout = DefaultTimeout) => HandleAlert(alert => alert.Dismiss(), timeout);

    // ---- Assertions: inside Assert.EnterMultipleScope() they are reported together ----

    public void VerifyTextVisible(string expectedText, IWebElement element, int timeout = DefaultTimeout) =>
        Assert.That(WaitForElementVisible(element, timeout).Text.Trim(), Does.Contain(expectedText));

    public void VerifyInnerTextVisible(string expectedText, IWebElement element) =>
        Assert.That(WaitForElementVisible(element).GetAttribute(InnerText), Does.Contain(expectedText));

    public void VerifyTextIsNotDisplayedOnPage(string text) =>
        Assert.That(IsTextNotDisplayedOnPage(text), Is.True, $"The text \"{text}\" is displayed");

    public void VerifyElementVisible(IWebElement element, int timeout = DefaultTimeout, string? message = null) =>
        Assert.That(IsVisible(element, timeout), Is.True, message ?? $"{element} is not visible");

    public void VerifyElementInvisible(IWebElement element, int timeout = DefaultTimeout) =>
        Assert.That(IsInvisible(element, timeout), Is.True, $"{element} is still visible");

    public void VerifyNestedElementVisible(IWebElement parent, By child) =>
        Assert.That(IsNestedElementVisible(parent, child), Is.True, $"{child} is not visible inside {parent}");

    public void VerifyElementSelected(IWebElement element) =>
        Assert.That(WaitForElementVisible(element).Selected, Is.True, $"{element} is not selected");

    public void VerifyElementEnabled(IWebElement element) =>
        Assert.That(element.Enabled, Is.True, $"{element} is disabled");

    public void VerifyElementDisabled(IWebElement element) =>
        Assert.That(element.GetAttribute(Constants.ElementDisabled), Is.EqualTo("true"), $"{element} is not disabled");

    public void VerifyElementAttributeNotExist(IWebElement element, string attribute, int timeout = DefaultTimeout) =>
        Assert.That(WaitForElementVisible(element, timeout).GetAttribute(attribute), Is.Null);

    public void VerifyCurrentUrlIsCorrect(string url)
    {
        Succeeds(() => WaitForUrlContains(url));
        Assert.That(Uri.UnescapeDataString(Driver.Url), Does.Contain(url));
    }

    public void VerifyLinkOpensInNewTab(IWebElement link, IWebElement elementOfOpenedPage)
    {
        string current = GetCurrentWindowHandle();
        ReadOnlyCollection<string> handles = GetWindowHandles();
        ClickOnElement(link);
        SwitchToNewWindow(handles);
        VerifyElementVisible(elementOfOpenedPage);
        CloseCurrentTab();
        SwitchToWindow(current);
    }

    public void VerifyLinkOpensInCurrentTab(IWebElement link, IWebElement elementOfOpenedPage)
    {
        string url = Driver.Url;
        ClickOnVisibleElement(link);
        WaitForPageLoaded();
        VerifyElementVisible(elementOfOpenedPage);
        NavigateToUrl(url);
    }

    private static By ByText(string text) => By.XPath($"//*[text()={StringUtils.XpathExpression(text)}]");

    private static By ByNormalizedText(string tag, string text) =>
        By.XPath($"//{tag}[normalize-space(translate(., ' ', ' ')) = {StringUtils.XpathExpression(text)}]");

    private static bool HasNoDisabledMarker(IWebElement element) =>
        element.GetAttribute(Constants.ElementDisabled) == null
        && element.GetAttribute(Constants.ElementClass)?.Contains(Constants.ElementDisabled) != true;

    private static IEnumerable<string> TextsOf(IWebElement element)
    {
        yield return element.Text;
        yield return element.GetAttribute(Constants.ElementValue) ?? "";
        yield return element.GetAttribute(InnerText) ?? "";
    }

    private void ClickIfVisible(string xpath)
    {
        if (IsVisible(xpath, Constants.Timeout2S))
        {
            WaitForElementVisible(xpath).Click();
        }
    }

    private void HandleAlert(Action<IAlert> action, int timeout)
    {
        try
        {
            action(WaitForAlert(timeout));
        }
        catch (WebDriverTimeoutException)
        {
            Logger.Info("No alert within {Timeout} s", timeout);
        }
    }

    private void SwitchToWindowWhere(Predicate<IWebDriver> matches, string description)
    {
        string current = Driver.CurrentWindowHandle;
        foreach (string handle in Driver.WindowHandles)
        {
            if (matches(Driver.SwitchTo().Window(handle)))
            {
                return;
            }
        }
        SwitchToWindow(current);
        throw new NoSuchWindowException($"There is no window {description}");
    }

    /// <summary>Firefox sometimes never reports that going back has finished.</summary>
    private void NavigateBackFirefox()
    {
        ITimeouts timeouts = Driver.Manage().Timeouts();
        TimeSpan original = timeouts.PageLoad;
        timeouts.PageLoad = TimeSpan.FromSeconds(Constants.Timeout5S);
        try
        {
            Driver.Navigate().Back();
        }
        catch (WebDriverTimeoutException)
        {
            Logger.Warn("Navigating back timed out");
        }
        finally
        {
            timeouts.PageLoad = original;
        }
    }
}
