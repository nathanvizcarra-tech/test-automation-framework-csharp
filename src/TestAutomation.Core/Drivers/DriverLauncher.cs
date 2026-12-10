using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Edge;
using OpenQA.Selenium.Firefox;
using OpenQA.Selenium.IE;
using OpenQA.Selenium.Remote;
using OpenQA.Selenium.Safari;
using TestAutomation.Core.Helpers;

namespace TestAutomation.Core.Drivers;

/// <summary>
/// Starts a browser session. A blank server or <c>local</c> starts the browser on this machine (Selenium Manager
/// downloads the matching driver). Anything else is treated as a Selenium Grid URL.
/// </summary>
public static class DriverLauncher
{
    public static bool IsLocal(string? seleniumServer) =>
        string.IsNullOrWhiteSpace(seleniumServer)
        || seleniumServer.Trim().Equals(Constants.LocalSeleniumServer, StringComparison.OrdinalIgnoreCase);

    public static WebDriver Launch(DriverOptions options, string? seleniumServer) =>
        IsLocal(seleniumServer) ? LaunchLocal(options) : LaunchOnGrid(options, seleniumServer!.Trim());

    private static WebDriver LaunchLocal(DriverOptions options) => options switch
    {
        ChromeOptions chrome => new ChromeDriver(chrome),
        EdgeOptions edge => new EdgeDriver(edge),
        FirefoxOptions firefox => new FirefoxDriver(firefox),
        SafariOptions safari => new SafariDriver(safari),
        InternetExplorerOptions ie => new InternetExplorerDriver(ie),
        _ => throw new ArgumentException($"No local driver for {options.GetType().Name}"),
    };

    /// <summary>Selenium for .NET reports a refused session as one of two general exceptions.</summary>
    public static bool IsSessionNotCreated(Exception e) =>
        e is InvalidOperationException or WebDriverException
        && e.Message.Contains("session not created", StringComparison.OrdinalIgnoreCase);

    private static WebDriver LaunchOnGrid(DriverOptions options, string seleniumServer)
    {
        if (!Uri.TryCreate(seleniumServer, UriKind.Absolute, out Uri? grid))
        {
            throw new ArgumentException($"seleniumServer is not a valid URL: {seleniumServer}");
        }
        try
        {
            return new RemoteWebDriver(grid, options);
        }
        catch (Exception e) when (IsSessionNotCreated(e))
        {
            // Freshly started Grid nodes sometimes refuse the first session; one retry is enough in practice.
            return new RemoteWebDriver(grid, options);
        }
    }
}
