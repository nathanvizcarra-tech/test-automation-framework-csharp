using OpenQA.Selenium.Appium;
using TestAutomation.Core.Entities;
using TestAutomation.Core.Helpers;

namespace TestAutomation.Core.Mobile;

/// <summary>Session options for each run type, on a local device or in the device cloud.</summary>
public static class MobileCapabilities
{
    private const int NativeCommandTimeoutSeconds = 3600;

    /// <summary>Package (Android) or bundle id (iOS) of the app under test.</summary>
    public static string StartApp => (RunContext.RunType == MobileDriverPool.NativeAndroid, IsMainApp) switch
    {
        (true, true) => Constants.AndroidMainPackage,
        (true, false) => Constants.AndroidSecondaryPackage,
        (false, true) => Constants.IosMainBundleId,
        (false, false) => Constants.IosSecondaryBundleId,
    };

    public static string StartActivity => IsMainApp ? Constants.AndroidMainActivity : Constants.AndroidSecondaryActivity;

    private static bool IsMainApp => RunContext.StartApp == Constants.MainApp;

    public static AppiumOptions IosNativeApp()
    {
        AppiumOptions options = ForIos(out _);
        Set(options, "bundleId", StartApp);
        Set(options, "noReset", true);
        Set(options, "fullReset", false);
        Set(options, "newCommandTimeout", NativeCommandTimeoutSeconds);
        Set(options, "autoWebview", false);
        Set(options, "startIWDP", true);
        Set(options, "waitForAppScript", "true");
        Set(options, "autoAcceptAlerts", false);
        Set(options, "iosInstallPause", 2000);
        Set(options, "wdaStartupRetries", 5);
        Set(options, "useNewWDA", false);
        if (!RunContext.IsKobiton)
        {
            Set(options, "xcodeOrgId", Constants.XcodeOrgId);
            Set(options, "xcodeSigningId", Constants.XcodeSigningId);
        }
        return options;
    }

    public static AppiumOptions AndroidNativeApp()
    {
        AppiumOptions options = ForAndroid(out _);
        Set(options, "appPackage", StartApp);
        Set(options, "appActivity", StartActivity);
        Set(options, "appWaitActivity", Constants.AndroidWaitActivity);
        Set(options, "noReset", true);
        Set(options, "fullReset", false);
        Set(options, "newCommandTimeout", NativeCommandTimeoutSeconds);
        Set(options, "autoWebview", false);
        Set(options, "recreateChromeDriverSessions", true);
        return options;
    }

    public static AppiumOptions IosWeb()
    {
        AppiumOptions options = ForIos(out DeviceInfo? device);
        options.BrowserName = device?.BrowserName ?? Constants.Safari;
        Set(options, "noReset", false);
        Set(options, "fullReset", false);
        Set(options, "safariAllowPopups", true);
        Set(options, "safariOpenLinksInBackground", true);
        Set(options, "safariIgnoreFraudWarning", true);
        Set(options, "nativeWebTap", true);
        if (RunContext.IsKobiton)
        {
            Set(options, "startIWDP", false);
            Set(options, "autoAcceptAlerts", true);
        }
        else
        {
            Set(options, "newCommandTimeout", 300);
            Set(options, "useNewWDA", true);
            Set(options, "wdaStartupRetries", 4);
            Set(options, "wdaStartupRetryInterval", 20000);
        }
        return options;
    }

    public static AppiumOptions AndroidWeb()
    {
        AppiumOptions options = ForAndroid(out DeviceInfo? device);
        options.BrowserName = device?.BrowserName ?? Constants.DefaultBrowser;
        Set(options, "deviceOrientation", "portrait");
        Set(options, "newCommandTimeout", 300);
        Set(options, "autoDismissAlerts", true);
        Set(options, "noReset", false);
        Set(options, "fullReset", false);
        return options;
    }

    private static AppiumOptions ForIos(out DeviceInfo? device)
    {
        var options = new AppiumOptions { PlatformName = Constants.IOS, AutomationName = Constants.XcuiTest };
        device = AddCloudDevice(options, Constants.IOS);
        if (device == null)
        {
            options.DeviceName = Constants.IosDeviceName;
            options.PlatformVersion = Constants.IosPlatformVersion;
            Set(options, "udid", Constants.IosUdid);
        }
        return options;
    }

    private static AppiumOptions ForAndroid(out DeviceInfo? device)
    {
        var options = new AppiumOptions { PlatformName = Constants.Android, AutomationName = Constants.UiAutomator2 };
        device = AddCloudDevice(options, Constants.Android);
        if (device == null)
        {
            options.DeviceName = Constants.AndroidDeviceName;
            options.PlatformVersion = Constants.AndroidPlatformVersion;
            Set(options, "udid", Constants.AndroidUdid);
        }
        Set(options, "disableAndroidWatchers", true);
        Set(options, "autoGrantPermissions", true);
        Set(options, "captureScreenshots", true);
        Set(options, "enableMultiWindows", true);
        Set(options, "chromeOptions", new Dictionary<string, object> { ["w3c"] = false });
        return options;
    }

    /// <summary>Picks a device when the run uses the device cloud; null for local runs.</summary>
    private static DeviceInfo? AddCloudDevice(AppiumOptions options, string platform)
    {
        if (!RunContext.IsKobiton)
        {
            return null;
        }
        using var kobiton = new Kobiton();
        DeviceInfo device = kobiton.GetDevice(platform);
        options.AddAdditionalAppiumOption("kobiton:runtime", Constants.KobitonRuntimeAppium);
        options.AddAdditionalAppiumOption("kobiton:deviceGroup", device.IsMyOrg ? Constants.Organization : Constants.Kobiton);
        if (device.IsMyOrg)
        {
            Set(options, "udid", device.Udid);
        }
        if (platform == Constants.Android)
        {
            options.DeviceName = device.DeviceName;
            options.PlatformVersion = device.PlatformVersion;
            options.AddAdditionalAppiumOption("kobiton:groupId", Constants.KobitonGroupId);
        }
        return device;
    }

    private static void Set(AppiumOptions options, string name, object value) =>
        options.AddAdditionalAppiumOption($"appium:{name}", value);
}
