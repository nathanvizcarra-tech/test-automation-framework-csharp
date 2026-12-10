using System.Drawing;
using NUnit.Framework;
using OpenQA.Selenium;
using OpenQA.Selenium.Appium;
using TestAutomation.Core.Common;
using TestAutomation.Core.Helpers;
using TestAutomation.Core.Mobile;

namespace TestAutomation.Core.Pages;

/// <summary>Base class of page objects for Safari on iOS and Chrome on Android.</summary>
public abstract class MobileBasePage : AbstractBasePage
{
    private const string SafariCloseAllTabsXpath =
        "//XCUIElementTypeButton[contains(@name,'Close All') or contains(@name,'Close Both') or contains(@name,'Close This')]";
    private const string ChromeDeclineSaveCardId = "com.android.chrome:id/autofill_save_card_cancel_button";

    [FindBy(XPath = "//XCUIElementTypeButton[@name='TabOverviewButton']")]
    private IWebElement BtnTabSafari { get; set; } = null!;

    [FindBy(XPath = "//XCUIElementTypeButton[contains(@name,'Close')]")]
    private IWebElement BtnConfirmCloseTabsSafari { get; set; } = null!;

    [FindBy(XPath = "//XCUIElementTypeButton[contains(@name,'New Private')]")]
    private IWebElement BtnNewPrivateTabSafari { get; set; } = null!;

    [FindBy(MobileId = "com.android.chrome:id/menu_button")]
    private IWebElement BtnMoreOptionsChrome { get; set; } = null!;

    [FindBy(XPath = "//android.widget.TextView[@text='History']")]
    private IWebElement BtnHistoryChrome { get; set; } = null!;

    [FindBy(MobileId = "com.android.chrome:id/clear_browsing_data_button")]
    private IWebElement BtnClearBrowsingDataChrome { get; set; } = null!;

    [FindBy(XPath = "//android.widget.Button[@text='Clear data']")]
    private IWebElement BtnClearDataChrome { get; set; } = null!;

    [FindBy(MobileId = "com.android.chrome:id/close_menu_id")]
    private IWebElement BtnCloseChrome { get; set; } = null!;

    protected AppiumDriver AppiumDriver => (AppiumDriver)Driver;

    public string DeviceName =>
        (Driver.Capabilities.GetCapability("deviceName") ?? Driver.Capabilities.GetCapability("appium:deviceName"))?.ToString() ?? "";

    public void Init(AppiumDriver driver)
    {
        Driver = driver;
        PageFactory.InitElements(driver, this, PlatformName);
    }

    public void OpenBrowser(string url)
    {
        NavigateToUrl(url);
        WaitForPageLoaded();
    }

    // ---- Contexts: the web page and the browser app around it ----

    public void ChangeDriverContextToWeb() => AppiumDriver.Context = AppiumDriver.Contexts.First(IsWebContext);

    public void ChangeDriverContextToNative() =>
        AppiumDriver.Context = AppiumDriver.Contexts.First(context => context.Contains("NATIVE"));

    public void SwitchToLastContextWeb()
    {
        string last = AppiumDriver.Contexts[^1];
        AppiumDriver.Context = IsWebContext(last)
            ? last
            : throw new NotFoundException($"The last context is '{last}', not a web view");
    }

    // ---- Alerts ----

    public void AcceptAlert() => Driver.SwitchTo().Alert().Accept();

    public void DismissAlert() => Driver.SwitchTo().Alert().Dismiss();

    /// <summary>Accepts the browser's own question, such as opening a pop-up, and returns to the web page.</summary>
    public void AcceptSafariAlert(int pauseSeconds = Constants.Timeout5S)
    {
        ChangeDriverContextToNative();
        try
        {
            Driver.FindElement(IsIos ? MobileBy.AccessibilityId("Allow") : MobileBy.Id("android:id/button1")).Click();
        }
        catch (NoSuchElementException)
        {
            Logger.Info("The alert is not displayed");
        }
        CommonActions.HoldOn(pauseSeconds);
        SwitchToLastContextWeb();
    }

    public void AcceptAlertAndSwitchToNewTab(int currentWindowIndex = 0)
    {
        if (IsIos)
        {
            AcceptSafariAlert();
        }
        else
        {
            WaitNumberOfWindows(currentWindowIndex + 1);
            SwitchToWindowIndex(currentWindowIndex + 1);
        }
    }

    // ---- Tabs: contexts on iOS, windows on Android ----

    public override int GetCurrentWindowIndex() =>
        IsIos ? AppiumDriver.Contexts.IndexOf(AppiumDriver.Context) + 1 : base.GetCurrentWindowIndex();

    public override void SwitchToWindowIndex(int index)
    {
        if (IsIos)
        {
            AppiumDriver.Context = AppiumDriver.Contexts[index - 1];
        }
        else
        {
            base.SwitchToWindowIndex(index);
        }
    }

    public override void SwitchToNextWindow() => SwitchToWindowIndex(GetCurrentWindowIndex() + 1);

    public override void CloseCurrentTab()
    {
        int previous = Math.Max(1, GetCurrentWindowIndex() - 1);
        Driver.Close();
        CommonActions.HoldOn(Constants.Timeout3S);
        SwitchToWindowIndex(previous);
    }

    public void CloseCurrentTabAndSwitchToLastContextWeb()
    {
        CloseCurrentTab();
        SwitchToLastContextWeb();
    }

    public override void OpenUrlInNewTab(string url)
    {
        Driver.ExecuteScript("window.open();");
        AcceptSafariAlert();
        WaitForPageLoaded();
        SwitchToWindowTitle("");
        NavigateToUrl(url);
    }

    public void CloseAllTabsSafari()
    {
        ChangeDriverContextToNative();
        TapAndHoldOnElement(BtnTabSafari);
        IReadOnlyList<IWebElement> buttons = WaitForAllElementsPresent(SafariCloseAllTabsXpath);
        bool needsConfirmation = buttons.Count > 1;
        buttons[0].Click();
        if (needsConfirmation)
        {
            BtnConfirmCloseTabsSafari.Click();
        }
    }

    public void SwitchToPrivateModeOnIos()
    {
        ChangeDriverContextToNative();
        if (!IsElementPresent("//XCUIElementTypeOther[contains(@name, 'IsPrivate=true')]", Constants.Timeout5S))
        {
            TapAndHoldOnElement(BtnTabSafari);
            BtnNewPrivateTabSafari.Click();
        }
    }

    /// <summary>Clears Chrome's history through its menu; problems are logged only.</summary>
    public void ClearBrowsingDataOnAndroid()
    {
        try
        {
            ChangeDriverContextToNative();
            By declineSaveCard = MobileBy.Id(ChromeDeclineSaveCardId);
            if (IsElementPresent(declineSaveCard, Constants.Timeout5S))
            {
                Driver.FindElement(declineSaveCard).Click();
            }
            BtnMoreOptionsChrome.Click();
            BtnHistoryChrome.Click();
            BtnClearBrowsingDataChrome.Click();
            BtnClearDataChrome.Click();
            BtnCloseChrome.Click();
        }
        catch (WebDriverException e)
        {
            Logger.Warn("Could not clear the browsing data: {Error:l}", e.Message);
        }
    }

    // ---- Touch ----

    public void TapOnElement(IWebElement element) => TouchGestures.Tap(Driver, TouchGestures.CenterOf(element));

    public void TapAndHoldOnElement(IWebElement element) => TapAndHoldOnPoint(TouchGestures.CenterOf(element));

    public void TapAndHoldOnPoint(Point point) => TouchGestures.Tap(Driver, point, Constants.Timeout3S * 1000);

    public void TapOnNativeAppByCoordinate(double x, double y) =>
        Driver.ExecuteScript("mobile: tap", new Dictionary<string, object> { ["x"] = x, ["y"] = y });

    /// <summary>Converts a point of the web page to screen coordinates, and switches to the native context.</summary>
    public (double X, double Y) GetWebElementCoordinateOnNative(double x, double y)
    {
        double webWidth = Convert.ToDouble(Driver.ExecuteScript("return window.innerWidth || document.body.clientWidth"));
        double webHeight = Convert.ToDouble(Driver.ExecuteScript("return window.innerHeight || document.body.clientHeight"));
        ChangeDriverContextToNative();
        Size screen = Driver.Manage().Window.Size;
        double bars = screen.Height - webHeight;
        double top = DeviceName.Contains(Constants.Ipad) ? bars
            : DeviceName.Contains(Constants.Iphone) ? bars / 2 + 5
            : 0;
        return (x * screen.Width / webWidth, y + top);
    }

    /// <summary>Types without clearing first.</summary>
    public override void SendKeys(IWebElement element, string text, int timeout = DefaultTimeout) =>
        WaitForElementVisible(element, timeout).SendKeys(text);

    /// <summary>The first visible element among the XPaths, or null.</summary>
    public IWebElement? GetWebElementVisible(IEnumerable<string> xpaths) =>
        xpaths.Select(xpath => WaitForElementPresent(xpath)).FirstOrDefault(element => element.Displayed);

    public void VerifyElementNotClickable(IWebElement element, int timeout = DefaultTimeout) =>
        Assert.That(IsElementClickable(element, timeout), Is.False, $"{element} is clickable");

    private static bool IsWebContext(string context) => context.StartsWith("WEBVIEW") || context == "CHROMIUM";
}
