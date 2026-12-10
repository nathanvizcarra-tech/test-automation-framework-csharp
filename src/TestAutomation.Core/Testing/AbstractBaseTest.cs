using System.Reflection;
using System.Text.Json.Nodes;
using NUnit.Framework;
using NUnit.Framework.Interfaces;
using OpenQA.Selenium;
using TestAutomation.Core.Helpers;

namespace TestAutomation.Core.Testing;

/// <summary>
/// What all browser and device tests share: a session and initialised page objects before each test, a screenshot
/// when it fails, and the end of the session after it. Every test runs in its own instance of the class, so
/// tests can run in parallel.
/// </summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public abstract class AbstractBaseTest
{
    private WebDriver? _driver;
    private string _translationsPath = "";

    protected AbstractBaseTest() => Logger = LogHelper.For(GetType());

    protected LogHelper Logger { get; }

    protected WebDriver Driver =>
        _driver ?? throw new InvalidOperationException("No session is open: this is an API test, or the session did not start");

    /// <summary>Driver used for navigation.</summary>
    protected virtual IWebDriver Navigator => Driver;

    /// <summary>API tests start no browser. Set by the <c>isAPITest</c> parameter or by overriding this property.</summary>
    protected virtual bool IsApiTest => ParameterHelper.GetBool(Constants.IsApiTest);

    protected string WebsiteLanguage => ParameterHelper.Get(Constants.WebsiteLanguage, Constants.DefaultLanguage);

    protected bool IsProductionEnv => Profile("ENV") == "Production";

    protected bool IsStagingEnv => Profile("ENV") == "Staging";

    [SetUp]
    public void StartTestSession()
    {
        if (!IsApiTest)
        {
            _driver = StartSession();
            InitPages();
        }
    }

    [TearDown]
    public void EndTestSession()
    {
        if (_driver == null)
        {
            return;
        }
        try
        {
            if (TestContext.CurrentContext.Result.Outcome.Status == TestStatus.Failed)
            {
                ScreenshotUtils.TakeFailureScreenshot(TestContext.CurrentContext.Test.Name, _driver);
            }
            EndSession();
        }
        catch (WebDriverException e)
        {
            Logger.Warn("Ignoring error while ending the session: {Error:l}", e.Message);
        }
        finally
        {
            _driver = null;
        }
    }

    protected abstract WebDriver StartSession();

    /// <summary>Initialises the page objects declared as fields of the test class.</summary>
    protected abstract void InitPages();

    protected virtual void EndSession() => Driver.Quit();

    /// <summary>
    /// Passes every field of type <typeparamref name="TPage"/> on this class and its base classes to
    /// <paramref name="init"/>, creating the page when the field is null.
    /// </summary>
    protected void InitPagesOfType<TPage>(Action<TPage> init)
        where TPage : class
    {
        const BindingFlags declaredFields =
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        for (Type? type = GetType(); type != null && type != typeof(object); type = type.BaseType)
        {
            foreach (FieldInfo field in type.GetFields(declaredFields))
            {
                if (!typeof(TPage).IsAssignableFrom(field.FieldType))
                {
                    continue;
                }
                var page = (TPage?)field.GetValue(this);
                if (page == null)
                {
                    page = (TPage)Activator.CreateInstance(field.FieldType, nonPublic: true)!;
                    field.SetValue(this, page);
                }
                init(page);
            }
        }
    }

    // ---- Profile ----

    /// <summary>A value of the active profile, such as <c>BASE_URL</c>; fails when it is not set.</summary>
    protected static string Profile(string key) => ParameterHelper.GetRequired(key);

    /// <summary>Switches the whole run to another profile, e.g. <c>production</c>.</summary>
    protected static void ChangeProfile(string profile)
    {
        if (!ParameterHelper.Profile.Equals(profile, StringComparison.OrdinalIgnoreCase))
        {
            ParameterHelper.UseProfile(profile);
        }
    }

    // ---- Navigation ----

    /// <param name="key">Profile key that holds the URL.</param>
    protected void LoadUrl(string key) => NavigateToUrl(Profile(key));

    protected void NavigateToUrl(string url) => Navigator.Navigate().GoToUrl(url);

    /// <summary>Opens the path that belongs to the active environment.</summary>
    protected void NavigateToUrlByEnv(string pathProduction, string pathStaging, string baseUrl) =>
        NavigateToUrl(baseUrl + (IsProductionEnv ? pathProduction : pathStaging));

    protected void FullScreenMode() => Driver.Manage().Window.FullScreen();

    // ---- Translations ----

    /// <param name="pathTemplate">Translation file below <c>Resources</c>, with <c>{0}</c> for the language code.</param>
    protected void InitWebsiteTranslation(string pathTemplate) => _translationsPath = pathTemplate;

    protected JsonObject GetTranslations(string? language = null) =>
        LanguageHelper.GetTranslations(_translationsPath, language ?? WebsiteLanguage);

    protected string GetTranslation(string key, string? language = null) =>
        GetTranslations(language)[key]?.ToString() ?? throw new KeyNotFoundException($"No translation for '{key}'");
}
