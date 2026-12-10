using System.Drawing;
using NUnit.Framework;
using OpenQA.Selenium;
using OpenQA.Selenium.Appium;
using TestAutomation.Core.Common;
using TestAutomation.Core.Helpers;
using TestAutomation.Core.Mobile;

namespace TestAutomation.Core.Pages;

/// <summary>Direction in which the finger moves.</summary>
public enum SwipeDirection
{
    Up,
    Down,
    Left,
    Right,
}

/// <summary>Base class of page objects for native Android and iOS apps.</summary>
public abstract class NativeBasePage : PageBase
{
    private const string NativeApp = "NATIVE_APP";
    private const string WebView = "WEBVIEW";
    private const string ChromePackage = "com.android.chrome";
    private const string IosSettingsBundleId = "com.apple.Preferences";
    private const string IosLoadingIcon = "//XCUIElementTypeOther[@name=\"SVProgressHUD\"]";
    private const string IosKeyboardDone =
        "//XCUIElementTypeToolbar[@name=\"Toolbar\"]//XCUIElementTypeButton[@name=\"Done\"]"
        + " | //XCUIElementTypeKeyboard//XCUIElementTypeButton[@name=\"Search\"]";
    private const int AndroidBackKey = 4;
    private const int MaxSwipes = 25;

    protected AppiumDriver AppiumDriver => (AppiumDriver)Driver;

    protected string CellXpath => IsIos ? ".//XCUIElementTypeCell" : ".//android.view.ViewGroup";

    public void Init(AppiumDriver driver)
    {
        Driver = driver;
        PageFactory.InitElements(driver, this, PlatformName);
    }

    // ---- Waiting ----

    public void WaitForLoadingIconDisappears()
    {
        if (IsIos)
        {
            WaitForElementIsNotPresent(By.XPath(IosLoadingIcon));
        }
    }

    public void WaitForElementIsNotPresent(By locator, int timeout = DefaultTimeout) =>
        WaitForNumberOfElementsToBe(locator, 0, timeout);

    /// <summary>The cells (iOS) or view groups (Android) inside an element.</summary>
    public IReadOnlyList<IWebElement> WaitForNestedElementsVisible(IWebElement parent, int timeout = DefaultTimeout) =>
        WaitForNestedElementsVisible(parent, By.XPath(CellXpath), timeout);

    public IWebElement WaitForElementEnabled(IWebElement element, int timeout = DefaultTimeout) =>
        WaitFor(driver => !ExpectedConditions.ElementIsStale(element)(driver) && element.Enabled ? element : null, timeout);

    public IWebElement WaitForElementContainsText(IWebElement element, string text, int timeout = DefaultTimeout) =>
        WaitFor(_ => element.Text.Contains(text) ? element : null, timeout);

    public bool IsElementEnabled(IWebElement element, int timeout = DefaultTimeout) =>
        Succeeds(() => WaitForElementEnabled(element, timeout));

    // ---- Tapping ----

    public void ClickOnElement(IWebElement element, int timeout = DefaultTimeout) =>
        WaitForElementEnabled(element, timeout).Click();

    public void ClickOnElement(string xpath, int timeout = DefaultTimeout) =>
        ClickOnElement(WaitForElementPresent(xpath, timeout), timeout);

    public void ClickOnVisibleElement(IWebElement element, int timeout = DefaultTimeout) =>
        WaitForElementVisible(element, timeout).Click();

    /// <summary>For elements of a web view.</summary>
    public void ClickOnElementByJs(IWebElement element) => Driver.ExecuteScript("arguments[0].click();", element);

    public void TapOnElement(IWebElement element) => TapOnPoint(TouchGestures.CenterOf(element));

    public void TapOnPoint(Point point) => TouchGestures.Tap(Driver, point);

    /// <summary>Taps just above and left of the element, e.g. to close a pop-up.</summary>
    public void TapOutsideElement(IWebElement element)
    {
        Point location = WaitForElementVisible(element).Location;
        TapOnPoint(new Point(location.X - 10, location.Y - 10));
    }

    public void AcceptAlert() => Driver.SwitchTo().Alert().Accept();

    public void DismissAlert() => Driver.SwitchTo().Alert().Dismiss();

    // ---- Typing ----

    /// <summary>Replaces the text of an input and hides the keyboard. Does not type empty text.</summary>
    public void SendKeys(IWebElement element, string? text)
    {
        if (!string.IsNullOrEmpty(text))
        {
            WaitForElementEnabled(element);
            try
            {
                element.Clear();
            }
            catch (WebDriverException e)
            {
                Logger.Info("Some cloud devices cannot clear inputs: {Error:l}", e.Message);
            }
            element.SendKeys(text);
        }
        HideKeyboard();
    }

    /// <summary>Clears an iOS text area, which ignores <see cref="IWebElement.Clear"/>, key by key.</summary>
    public void ClearTextAreaIos(IWebElement element)
    {
        IWebElement textView = element.TagName == "XCUIElementTypeTextView"
            ? element
            : element.FindElement(By.XPath(".//XCUIElementTypeTextView"));
        element.SendKeys(string.Concat(Enumerable.Repeat(Keys.Backspace, textView.Text.Length)));
    }

    public void HideKeyboard()
    {
        if (!IsIos)
        {
            AppiumDriver.HideKeyboard();
        }
        else if (IsElementPresent(IosKeyboardDone, Constants.Timeout3S))
        {
            ClickOnElement(IosKeyboardDone);
        }
    }

    public void PressBackKeyAndroid() => Mobile("pressKey", ("keycode", AndroidBackKey));

    // ---- Swiping and scrolling ----

    public void Swipe(Point start, Point end, int durationMs = 500) => TouchGestures.Swipe(Driver, start, end, durationMs);

    /// <summary>Swipes over the element, or over the whole screen when it is null.</summary>
    /// <param name="direction">Direction in which the finger moves: <c>Up</c> shows what is further down.</param>
    /// <param name="element">Area to swipe in.</param>
    /// <param name="offset">Part of the area left free at each end, from 0 to 0.5.</param>
    public void SwipeAction(SwipeDirection direction, IWebElement? element = null, double offset = 0.1)
    {
        Rectangle area = element == null
            ? new Rectangle(Point.Empty, Driver.Manage().Window.Size)
            : new Rectangle(element.Location, element.Size);
        (Point start, Point end) = GetSwipePoints(area, direction, offset);
        Swipe(start, end);
        CommonActions.HoldOnMs(200);
    }

    public void SwipeToBottomAndroid() => SwipeAction(SwipeDirection.Up, offset: 0.2);

    public void SwipeToTopAndroid() => SwipeAction(SwipeDirection.Down, offset: 0.2);

    public void SwipeToTopScreen()
    {
        for (int i = 0; i < Constants.MaxRetryCount; i++)
        {
            string before = Driver.PageSource;
            SwipeAction(SwipeDirection.Down);
            CommonActions.HoldOn(Constants.Timeout1S);
            if (IsEndOfPage(before))
            {
                return;
            }
        }
    }

    /// <summary>True when the last swipe changed nothing.</summary>
    public bool IsEndOfPage(string previousPageSource) => previousPageSource == Driver.PageSource;

    public void DragAndDropElement(IWebElement from, IWebElement to) =>
        Swipe(TouchGestures.CenterOf(from), TouchGestures.CenterOf(to));

    public IWebElement ScrollDownToElement(string xpath, double offset = 0.3) =>
        SwipeToElement(By.XPath(xpath), SwipeDirection.Up, offset);

    public IWebElement ScrollUpToElement(string xpath, double offset = 0.3) =>
        SwipeToElement(By.XPath(xpath), SwipeDirection.Down, offset);

    /// <summary>Swipes until the element is visible; fails the test at the end of the page.</summary>
    public IWebElement SwipeToElement(By locator, SwipeDirection direction, double offset = 0.3) =>
        SwipeToElement(() => IsVisible(locator, Constants.Timeout3S), () => Driver.FindElement(locator),
            locator.ToString()!, direction, offset);

    public IWebElement SwipeToElement(IWebElement element, SwipeDirection direction, double offset = 0.3) =>
        SwipeToElement(() => IsVisible(element, Constants.Timeout3S), () => element,
            element.ToString()!, direction, offset);

    public void ScrollToMobileElement(IWebElement element)
    {
        if (IsIos)
        {
            ScrollToElementIos(element);
        }
        else
        {
            SwipeToElement(element, SwipeDirection.Up);
        }
    }

    public void ScrollToElementIos(IWebElement element)
    {
        try
        {
            Mobile("scrollToElement", ("elementId", IdOf(element)));
        }
        catch (WebDriverException e)
        {
            Logger.Info("The element may already be displayed: {Error:l}", e.Message);
        }
    }

    public void ScrollToElementByValueIos(string value) =>
        Mobile("scroll", ("direction", "down"), ("predicateString", $"value == '{value.Replace("'", "\\'")}'"));

    /// <param name="direction"><c>up</c>, <c>down</c>, <c>left</c> or <c>right</c>.</param>
    /// <param name="element">Element to swipe, or null for the whole app.</param>
    public void SwipeOnIos(string direction, IWebElement? element = null)
    {
        if (element == null)
        {
            Mobile("swipe", ("direction", direction));
        }
        else
        {
            Mobile("swipe", ("direction", direction), ("elementId", IdOf(element)));
        }
    }

    /// <param name="element">The picker wheel.</param>
    /// <param name="order"><c>next</c> or <c>previous</c>.</param>
    /// <param name="offset">How far from the middle of the wheel to tap, e.g. 0.15.</param>
    public void SelectPickerWheel(IWebElement element, string order, double offset) =>
        Mobile("selectPickerWheelValue", ("order", order), ("offset", offset), ("elementId", IdOf(element)));

    public IWebElement ScrollToText(string text, bool isExact = true) =>
        FindByUiAutomator(StringUtils.ScrollToVisibleText(text, isExact));

    public IWebElement ScrollToId(string id) => FindByUiAutomator(StringUtils.ScrollToId(id));

    public IWebElement ScrollToId(string id, string text) => FindByUiAutomator(StringUtils.ScrollToIdAndText(id, text));

    public IWebElement ScrollToIdChildText(string id, string text) =>
        FindByUiAutomator(StringUtils.ScrollToIdChildText(id, text));

    public IWebElement ScrollToIdHorizontalChildText(string id, string text) =>
        FindByUiAutomator(StringUtils.ScrollToIdHorizontalChildText(id, text));

    // ---- Web views inside the app ----

    public void SwitchToNative() => AppiumDriver.Context = NativeApp;

    /// <summary>Waits for a web view of the app under test and switches to it.</summary>
    public void SwitchToAvailableWebView(int timeout = DefaultTimeout) =>
        AppiumDriver.Context = WaitFor(_ => AppiumDriver.Contexts.FirstOrDefault(IsAppWebView), timeout);

    /// <summary>Waits for a web view of the app that shows the page with this title.</summary>
    public void SwitchToWebViewByTitle(string title, int timeout = DefaultTimeout) =>
        WaitFor(_ => AppiumDriver.Contexts.Where(IsAppWebView).Any(context =>
        {
            AppiumDriver.Context = context;
            return Driver.Title == title;
        }), timeout);

    /// <summary>Switches to the Chrome web view (local) or the first one offered (device cloud).</summary>
    public void SwitchToBrowserWebView(int timeout = Constants.Timeout120S) =>
        AppiumDriver.Context = WaitFor(_ => AppiumDriver.Contexts.FirstOrDefault(
            context => RunContext.IsKobiton ? context != NativeApp : context == "WEBVIEW_chrome"), timeout);

    public void SwitchToWindowByTitle(string title, int timeout = Constants.Timeout120S) =>
        WaitFor(driver => driver.WindowHandles.Any(handle =>
            driver.SwitchTo().Window(handle).Title.Equals(title, StringComparison.OrdinalIgnoreCase)), timeout);

    public void SwitchToLastWindowHandle() => Driver.SwitchTo().Window(Driver.WindowHandles[^1]);

    public void CloseAllTabsInBrowser()
    {
        foreach (string handle in Driver.WindowHandles)
        {
            Driver.SwitchTo().Window(handle);
            Driver.Close();
        }
    }

    // ---- Apps and connections ----

    public void LaunchSafari()
    {
        AppiumDriver.TerminateApp(Constants.SafariBundleId);
        AppiumDriver.ActivateApp(Constants.SafariBundleId);
    }

    public void LaunchChrome()
    {
        AppiumDriver.TerminateApp(ChromePackage);
        AppiumDriver.ActivateApp(ChromePackage);
    }

    public void TurnAllConnectionsOffAndroid() => SetConnectivityAndroid(("wifi", false), ("data", false));

    public void TurnAllConnectionsOnAndroid() => SetConnectivityAndroid(("wifi", true), ("data", true));

    /// <summary>Android: by command. iOS: through the Settings app.</summary>
    public void SetWiFi(bool isEnabled)
    {
        if (!IsIos)
        {
            SetConnectivityAndroid(("wifi", isEnabled));
            return;
        }
        By back = By.XPath("//XCUIElementTypeNavigationBar//XCUIElementTypeButton");
        By wiFiCell = By.XPath("//XCUIElementTypeCell[@name='Wi-Fi']");
        By wiFiSwitch = By.XPath("//XCUIElementTypeSwitch[@name='Wi-Fi']");
        AppiumDriver.ActivateApp(IosSettingsBundleId);
        while (IsElementPresent(back, Constants.Timeout1S))
        {
            ClickOnElement(Driver.FindElement(back));
        }
        ScrollToElementIos(WaitForElementPresent(wiFiCell));
        ClickOnElement(Driver.FindElement(wiFiCell));
        IWebElement toggle = WaitForElementPresent(wiFiSwitch);
        bool isOn = toggle.GetAttribute(Constants.ElementValue) == "1";
        if (isOn != isEnabled)
        {
            ClickOnElement(toggle);
        }
        AppiumDriver.TerminateApp(IosSettingsBundleId);
    }

    // ---- Text ----

    /// <summary>Looks for the text on the screen, scrolling down on Android.</summary>
    public bool IsTextPresent(string text)
    {
        string quoted = StringUtils.XpathExpression(text);
        if (IsIos)
        {
            return IsElementPresent($"//XCUIElementTypeStaticText[contains(@label, {quoted})]");
        }
        By locator = By.XPath($"//*[contains(normalize-space(@text), {quoted})]");
        return TrySwipeTo(() => IsVisible(locator, Constants.Timeout3S), SwipeDirection.Up, 0.3);
    }

    public void VerifyTextPresent(string text) =>
        Assert.That(IsTextPresent(text), Is.True, $"Text '{text}' is not displayed");

    internal static (Point Start, Point End) GetSwipePoints(Rectangle area, SwipeDirection direction, double offset)
    {
        int middleX = area.X + area.Width / 2;
        int middleY = area.Y + area.Height / 2;
        var top = new Point(middleX, area.Y + (int)(offset * area.Height));
        var bottom = new Point(middleX, area.Y + (int)((1 - offset) * area.Height));
        var left = new Point(area.X + (int)(offset * area.Width), middleY);
        var right = new Point(area.X + (int)((1 - offset) * area.Width), middleY);
        return direction switch
        {
            SwipeDirection.Up => (bottom, top),
            SwipeDirection.Down => (top, bottom),
            SwipeDirection.Left => (right, left),
            SwipeDirection.Right => (left, right),
            _ => throw new ArgumentOutOfRangeException(nameof(direction)),
        };
    }

    /// <summary>Runs one of Appium's <c>mobile:</c> commands.</summary>
    protected object? Mobile(string command, params (string Name, object Value)[] arguments) =>
        Driver.ExecuteScript($"mobile: {command}", arguments.ToDictionary(argument => argument.Name, argument => argument.Value));

    protected static string IdOf(IWebElement element)
    {
        while (element is IWrapsElement wrapper)
        {
            element = wrapper.WrappedElement;
        }
        return ((AppiumElement)element).Id;
    }

    private static bool IsAppWebView(string context) =>
        context.Contains(WebView) && context.Contains(Constants.AppWebviewContextKeyword);

    private IWebElement FindByUiAutomator(string query) => WaitForElementVisible(MobileBy.AndroidUIAutomator(query));

    private IWebElement SwipeToElement(
        Func<bool> isVisible, Func<IWebElement> find, string description, SwipeDirection direction, double offset)
    {
        if (!TrySwipeTo(isVisible, direction, offset))
        {
            Logger.Fail($"{description} is not on the screen, even after swiping to the end");
        }
        return find();
    }

    private bool TrySwipeTo(Func<bool> isVisible, SwipeDirection direction, double offset)
    {
        for (int i = 0; i < MaxSwipes; i++)
        {
            if (isVisible())
            {
                return true;
            }
            string before = Driver.PageSource;
            SwipeAction(direction, offset: offset);
            if (IsEndOfPage(before))
            {
                break;
            }
        }
        return isVisible();
    }

    private void SetConnectivityAndroid(params (string Name, object Value)[] connections)
    {
        Mobile("setConnectivity", connections);
        CommonActions.HoldOn(Constants.Timeout1S);
        var actual = (IDictionary<string, object>)Mobile("getConnectivity", ("services", connections.Select(c => c.Name).ToArray()))!;
        foreach ((string name, object value) in connections)
        {
            Assert.That(actual[name], Is.EqualTo(value), $"State of the {name} connection");
        }
    }
}
