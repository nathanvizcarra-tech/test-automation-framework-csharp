using System.Collections.Concurrent;
using System.ComponentModel;
using System.Diagnostics;
using OpenQA.Selenium;
using OpenQA.Selenium.Appium;
using OpenQA.Selenium.Appium.Android;
using OpenQA.Selenium.Appium.iOS;
using TestAutomation.Core.Common;
using TestAutomation.Core.Helpers;

namespace TestAutomation.Core.Mobile;

/// <summary>Keeps one device session per run type per thread, like <see cref="Drivers.WebDriverPool"/> does for browsers.</summary>
public sealed class MobileDriverPool
{
    public const string NativeIos = "native_iOS";
    public const string NativeAndroid = "native_Android";
    public const string SafariIos = "safari_iOS";
    public const string ChromeAndroid = "chrome_Android";

    private const int LocalAttempts = 2;
    private const int DeviceCloudAttempts = 12;
    private const string UiAutomatorTestServer = "io.appium.uiautomator2.server.test";

    private static readonly LogHelper Logger = LogHelper.For<MobileDriverPool>();
    private static readonly TimeSpan CommandTimeout = TimeSpan.FromSeconds(Constants.Timeout180S);

    private static readonly Dictionary<string, Func<AppiumOptions>> OptionsByRunType = new()
    {
        [NativeIos] = MobileCapabilities.IosNativeApp,
        [NativeAndroid] = MobileCapabilities.AndroidNativeApp,
        [SafariIos] = MobileCapabilities.IosWeb,
        [ChromeAndroid] = MobileCapabilities.AndroidWeb,
    };

    private readonly ThreadLocal<Dictionary<string, AppiumDriver>> _sessionsOfThread = new(() => []);
    private readonly ConcurrentDictionary<AppiumDriver, string> _openSessions = new();

    private MobileDriverPool()
    {
    }

    public static MobileDriverPool Instance { get; } = new();

    /// <summary>An open session of any thread, or null. The device cloud reuses one session for the whole run.</summary>
    public AppiumDriver? AnyOpenSession => _openSessions.Keys.FirstOrDefault(driver => driver.SessionId != null);

    /// <summary>The calling thread's session for this run type, started when there is none open.</summary>
    public AppiumDriver GetDriver(string runType, Uri appiumServer)
    {
        Dictionary<string, AppiumDriver> mine = _sessionsOfThread.Value!;
        if (mine.TryGetValue(runType, out AppiumDriver? existing))
        {
            if (existing.SessionId != null)
            {
                return existing;
            }
            _openSessions.TryRemove(existing, out _);
        }
        if (!OptionsByRunType.TryGetValue(runType, out Func<AppiumOptions>? options))
        {
            throw new ArgumentException(
                $"Unknown mobileRunType '{runType}'. Known: {string.Join(", ", OptionsByRunType.Keys)}");
        }
        AppiumDriver started = StartWithRetries(runType.Contains(Constants.Android), options(), appiumServer);
        mine[runType] = started;
        _openSessions[started] = runType;
        return started;
    }

    /// <summary>Closes the app under test and ends every session started by any thread.</summary>
    public void QuitAll()
    {
        foreach ((AppiumDriver driver, string runType) in _openSessions)
        {
            if (!_openSessions.TryRemove(driver, out _) || driver.SessionId == null)
            {
                continue;
            }
            if (runType is NativeIos or NativeAndroid)
            {
                Try("App was already closed", () => driver.TerminateApp(MobileCapabilities.StartApp));
            }
            Try("Ignoring error while ending a device session", driver.Quit);
        }
    }

    /// <summary>Runs <c>adb</c> with these arguments; problems are logged, not thrown.</summary>
    public static void ExecuteAdbCommand(params string[] arguments)
    {
        var start = new ProcessStartInfo("adb", arguments) { RedirectStandardOutput = true, UseShellExecute = false };
        try
        {
            using Process process = Process.Start(start)!;
            Logger.Info("[adb] {Output:l}", process.StandardOutput.ReadToEnd().Trim());
            process.WaitForExit();
            if (process.ExitCode != 0)
            {
                Logger.Warn("adb {Arguments:l} exited with code {Code}", string.Join(' ', arguments), process.ExitCode);
            }
        }
        catch (Win32Exception e)
        {
            Logger.Warn("Cannot run adb: {Error:l}", e.Message);
        }
    }

    private static AppiumDriver StartWithRetries(bool android, AppiumOptions options, Uri server)
    {
        string platform = android ? Constants.Android : Constants.IOS;
        int attempts = RunContext.IsKobiton ? DeviceCloudAttempts : LocalAttempts;
        for (int attempt = 1; ; attempt++)
        {
            try
            {
                if (!android)
                {
                    return new IOSDriver(server, options, CommandTimeout);
                }
                if (!RunContext.IsKobiton)
                {
                    // Wakes Chrome up, which otherwise may not accept the first session
                    ExecuteAdbCommand("shell", "am", "start", "-a", "android.intent.action.VIEW", "-d", "about:blank", "com.android.chrome");
                }
                return new AndroidDriver(server, options, CommandTimeout);
            }
            // An HTML answer comes from the cloud's gateway: trying again does not help
            catch (Exception e) when (e is WebDriverException or InvalidOperationException
                                      && attempt < attempts && !e.Message.Contains("html"))
            {
                Logger.Warn("{Platform:l} session attempt {Attempt}/{Attempts} failed: {Error:l}",
                    platform, attempt, attempts, e.Message);
                RecoverBeforeRetry(android);
            }
        }
    }

    private static void RecoverBeforeRetry(bool android)
    {
        if (android && !RunContext.IsKobiton)
        {
            ExecuteAdbCommand("uninstall", UiAutomatorTestServer);
        }
        CommonActions.HoldOn(android ? Constants.Timeout3S : Constants.Timeout10S);
    }

    private static void Try(string failureMessage, Action action)
    {
        try
        {
            action();
        }
        catch (WebDriverException e)
        {
            Logger.Info("{Message:l}: {Error:l}", failureMessage, e.Message);
        }
    }
}
