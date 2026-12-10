using OpenQA.Selenium;
using TestAutomation.Core.Drivers;
using TestAutomation.Core.Helpers;
using TestAutomation.Core.Pages;

namespace TestAutomation.Core.Testing;

/// <summary>Base class of desktop browser tests and API tests.</summary>
public abstract class BaseTest : AbstractBaseTest
{
    private WebDriverPool.Session? _session;

    /// <summary>Override to run the same tests in several browsers; see <c>BrowserOptions</c> for the names.</summary>
    protected virtual string BrowserName => ParameterHelper.Get(Constants.BrowserNameParameter, Constants.DefaultBrowser);

    protected virtual string SeleniumServer =>
        ParameterHelper.Get(Constants.SeleniumServerParameter, Constants.DefaultSeleniumServer);

    protected override IWebDriver Navigator => _session?.Decorated ?? base.Navigator;

    protected override WebDriver StartSession()
    {
        _session = WebDriverPool.Instance.GetSession(BrowserName, SeleniumServer);
        Logger.Info("{Browser:l} session {Session:l} ready", BrowserName, _session.Raw.SessionId);
        if (!BrowserName.Contains("headless"))
        {
            _session.Raw.Manage().Window.Maximize();
        }
        return _session.Raw;
    }

    protected override void InitPages() => InitPagesOfType<BasePage>(page => page.Init(Driver, _session!.Decorated));
}
