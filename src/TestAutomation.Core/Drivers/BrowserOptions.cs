using System.Collections.Concurrent;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Chromium;
using OpenQA.Selenium.Edge;
using OpenQA.Selenium.Firefox;
using OpenQA.Selenium.IE;
using OpenQA.Selenium.Safari;
using TestAutomation.Core.Helpers;

namespace TestAutomation.Core.Drivers;

/// <summary>
/// Browser configurations, looked up by the <c>browserName</c> parameter.
/// Projects can add or override entries with <see cref="Register"/>.
/// </summary>
public static class BrowserOptions
{
    public const string Chrome = "chrome";
    public const string ChromeHeadless = "chrome (headless)";
    public const string Firefox = "firefox";
    public const string FirefoxHeadless = "firefox (headless)";
    public const string Edge = "edge";
    public const string EdgeHeadless = "edge (headless)";
    public const string Safari = "safari";
    public const string InternetExplorer = "internet_explorer";

    private static readonly ConcurrentDictionary<string, Func<DriverOptions>> Registry = new()
    {
        [Chrome] = () => CreateChromium(new ChromeOptions(), headless: false),
        [ChromeHeadless] = () => CreateChromium(new ChromeOptions(), headless: true),
        [Firefox] = () => CreateFirefox(headless: false),
        [FirefoxHeadless] = () => CreateFirefox(headless: true),
        [Edge] = () => CreateChromium(new EdgeOptions(), headless: false),
        [EdgeHeadless] = () => CreateChromium(new EdgeOptions(), headless: true),
        [Safari] = () => new SafariOptions(),
        [InternetExplorer] = () => new InternetExplorerOptions { EnsureCleanSession = true },
    };

    public static IEnumerable<string> Names => Registry.Keys.Order();

    public static void Register(string browserName, Func<DriverOptions> options) => Registry[browserName] = options;

    public static DriverOptions ForBrowser(string browserName) =>
        Registry.TryGetValue(browserName, out var options)
            ? options()
            : throw new ArgumentException($"Unknown browserName '{browserName}'. Known: {string.Join(", ", Names)}");

    private static ChromiumOptions CreateChromium(ChromiumOptions options, bool headless)
    {
        options.AddArguments("--window-size=1440,900", "--disable-gpu");
        if (headless)
        {
            options.AddArguments("--headless=new", "--no-sandbox", "--disable-dev-shm-usage");
        }
        options.AddUserProfilePreference("download.default_directory", Constants.DownloadFolderPath);
        options.AddUserProfilePreference("download.prompt_for_download", false);
        options.AddUserProfilePreference("profile.default_content_settings.popups", 0);
        // Suppress the "change your password" breach warning, which covers the page
        options.AddUserProfilePreference("profile.password_manager_leak_detection", false);
        return options;
    }

    private static FirefoxOptions CreateFirefox(bool headless)
    {
        var options = new FirefoxOptions { UnhandledPromptBehavior = UnhandledPromptBehavior.Dismiss };
        // Grant geolocation without a permission prompt
        options.SetPreference("geo.enabled", true);
        options.SetPreference("geo.prompt.testing", true);
        options.SetPreference("geo.prompt.testing.allow", true);
        if (headless)
        {
            options.AddArguments("-headless", "-width", "1920", "-height", "1080");
        }
        return options;
    }
}
