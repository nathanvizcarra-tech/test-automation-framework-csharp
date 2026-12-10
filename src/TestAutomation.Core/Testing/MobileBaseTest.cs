using OpenQA.Selenium;
using OpenQA.Selenium.Appium;
using TestAutomation.Core.Common;
using TestAutomation.Core.Helpers;
using TestAutomation.Core.Mobile;
using TestAutomation.Core.Pages;

namespace TestAutomation.Core.Testing;

/// <summary>Base class of tests in a mobile browser: Safari on iOS or Chrome on Android.</summary>
public abstract class MobileBaseTest : AbstractBaseTest
{
    protected AppiumDriver MobileDriver => (AppiumDriver)Driver;

    protected bool IsIos => Constants.IOS.Equals(
        Driver.Capabilities.GetCapability("platformName")?.ToString(), StringComparison.OrdinalIgnoreCase);

    /// <summary>Id of the device cloud's session, or null on a local device.</summary>
    protected string? KobitonSessionId => Driver.Capabilities.GetCapability("appium:kobitonSessionId")?.ToString();

    protected override WebDriver StartSession()
    {
        RunContext.RunMode = ParameterHelper.Get(Constants.MobileRunModeParameter, "Local");
        RunContext.RunType = ParameterHelper.Get(Constants.MobileParameter, Constants.DefaultMobileBrowser);
        RunContext.StartApp = ParameterHelper.Get(Constants.MobileStartAppParameter, Constants.MainApp);
        RunContext.AppLanguage = ParameterHelper.Get(Constants.MobileAppLanguage, Constants.DefaultLanguage);
        AppiumServer.StartLocalService();

        if (RunContext.IsKobiton && MobileDriverPool.Instance.AnyOpenSession is { } open)
        {
            CommonActions.HoldOn(Constants.Timeout5S);
            return open;
        }
        Logger.Info("Starting {RunType:l} ({RunMode:l})", RunContext.RunType, RunContext.RunMode);
        return MobileDriverPool.Instance.GetDriver(RunContext.RunType, AppiumServer.GetServerUrl());
    }

    protected override void InitPages() => InitPagesOfType<MobileBasePage>(page => page.Init(MobileDriver));

    protected void ActivateApp() => MobileDriver.ActivateApp(MobileCapabilities.StartApp);

    protected void TerminateApp()
    {
        try
        {
            MobileDriver.TerminateApp(MobileCapabilities.StartApp);
        }
        catch (WebDriverException e)
        {
            Logger.Warn("Could not terminate the app: {Error:l}", e.Message);
        }
    }
}
