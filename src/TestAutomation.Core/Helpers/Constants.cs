using TestAutomation.Core.Drivers;
using TestAutomation.Core.Mobile;

namespace TestAutomation.Core.Helpers;

/// <summary>Fixed names, paths and timeouts. Values that change during a run live in <see cref="RunContext"/>.</summary>
public static class Constants
{
    // Parameter names
    public const string BrowserNameParameter = "browserName";
    public const string SeleniumServerParameter = "seleniumServer";
    public const string ExecutionProfile = "profile";
    public const string MobileParameter = "mobileRunType";
    public const string MobileRunModeParameter = "mobileRunMode";
    public const string MobileStartAppParameter = "mobileStartApp";
    public const string MobileAppLanguage = "mobileAppLanguage";
    public const string WebsiteLanguage = "websiteLanguage";
    public const string IsApiTest = "isAPITest";
    public const string MaxRetry = "maxRetry";
    public const string LogLevel = "logLevel";
    public const string RelaxedHttpsValidation = "relaxedHttpsValidation";

    // Profile keys
    public const string BaseUrl = "BASE_URL";
    public const string ApiBaseUrl = "API_BASE_URL";

    // Defaults
    public const string DefaultBrowser = BrowserOptions.Chrome;
    public const string DefaultMobileBrowser = MobileDriverPool.ChromeAndroid;
    public const string LocalSeleniumServer = "local";
    public const string DefaultSeleniumServer = LocalSeleniumServer;

    // Input files: copied next to the test assembly by the build
    public static readonly string ResourcesDir = Path.Combine(AppContext.BaseDirectory, "Resources");
    public static readonly string TestDataFolder = Path.Combine(ResourcesDir, "testdatanew");
    public static readonly string UiTestDataPath = Path.Combine(ResourcesDir, "data", "TestDataNew.json");
    public static readonly string ApiTestDataPath = Path.Combine(ResourcesDir, "data", "TestDataAPI.json");
    public static readonly string GoogleSheetCredentialsPath = Path.Combine(ResourcesDir, "data", "google-sheet-credentials.json");
    public static readonly string KobitonCredentialPath = Path.Combine(ResourcesDir, "kobiton", "Credential.json");

    // Output files: written to the repository root, wherever the tests are started from
    public static readonly string RunDirectory = FindRunDirectory();
    public static readonly string DownloadFolderPath = Path.Combine(RunDirectory, "test-output", "download");
    public static readonly string SnapshotPath = Path.Combine(RunDirectory, "test-output", "snapshots");
    public static readonly string JsonOutputPath = Path.Combine(RunDirectory, "test-output", "json");
    public static readonly string LogFilePath = Path.Combine(RunDirectory, "test-output", "automation.log");
    public static readonly string ScreenshotComparisonDir = Path.Combine(RunDirectory, "Screenshot", "Comparison");
    public static readonly string BaselineDir = Path.Combine(RunDirectory, "Screenshot", "Baseline");
    public static readonly string CompareDir = Path.Combine(RunDirectory, "Screenshot", "Compare");

    // Appium
    public const string DefaultAppiumServer = "127.0.0.1";
    public const int DefaultAppiumPort = 3434;
    public const string IOS = "iOS";
    public const string Android = "Android";
    public const string Safari = "Safari";
    public const string XcuiTest = "XCUITest";
    public const string UiAutomator2 = "UiAutomator2";
    public const string Iphone = "iPhone";
    public const string Ipad = "iPad";
    public const string AppWebviewContextKeyword = "com.example";

    // Device cloud
    public const string Kobiton = "KOBITON";
    public const string Organization = "ORGANIZATION";
    public const string KobitonRuntimeAppium = "appium";
    public static readonly string KobitonGroupId = FromEnvironment("KOBITON_GROUP_ID");

    // Timeouts, in seconds unless the name says otherwise
    public const int Timeout1S = 1;
    public const int Timeout2S = 2;
    public const int Timeout3S = 3;
    public const int Timeout5S = 5;
    public const int Timeout10S = 10;
    public const int Timeout20S = 20;
    public const int Timeout30S = 30;
    public const int Timeout60S = 60;
    public const int Timeout120S = 120;
    public const int Timeout180S = 180;
    public const int Timeout300S = 300;
    public const int TimeoutEmail1800S = 1800;
    public const int Timeout500Ms = 500;
    public const int Timeout100Ms = 100;

    // Apps under test (replace with your own)
    public const string MainApp = "MainApp";
    public const string SecondaryApp = "SecondaryApp";
    public const string DefaultLanguage = "en-US";
    public const string SafariBundleId = "com.apple.mobilesafari";
    public const string IosMainBundleId = "com.example.mainapp";
    public const string IosSecondaryBundleId = "com.example.secondaryapp";
    public const string IosPlatformVersion = "16.7.2";
    public const string IosDeviceName = "iPhone 11";
    public const string XcodeSigningId = "iPhone Developer";
    public static readonly string XcodeOrgId = FromEnvironment("XCODE_ORG_ID");
    public static readonly string IosUdid = FromEnvironment("IOS_DEVICE_UDID");

    public const string AndroidMainPackage = "com.example.mainapp";
    public const string AndroidSecondaryPackage = "com.example.secondaryapp";
    public const string AndroidMainActivity = "com.example.mainapp.MainActivity";
    public const string AndroidSecondaryActivity = "com.example.secondaryapp.SplashActivity";
    public const string AndroidWaitActivity = "*";
    public const string AndroidPlatformVersion = "11";
    public static readonly string AndroidUdid = FromEnvironment("ANDROID_DEVICE_UDID");
    public static readonly string AndroidDeviceName = FromEnvironment("ANDROID_DEVICE_NAME");

    // AWS: access keys are read by the AWS SDK itself
    public static readonly string BucketName = FromEnvironment("AWS_S3_BUCKET");

    // Formats and element attributes
    public const string UiDateFormat = "dd MMM yyyy";
    public const string UiFullDateFormat = "dd MMMM yyyy";
    public const string ElementValue = "value";
    public const string ElementDisabled = "disabled";
    public const string ElementClass = "class";
    public const string BaselineComparisonLanguage = "English";
    public const int MaxRetryCount = 10;

    private static string FromEnvironment(string name) =>
        Environment.GetEnvironmentVariable(name) is { Length: > 0 } value ? value : $"<{name}>";

    private static string FindRunDirectory()
    {
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder != null; folder = folder.Parent)
        {
            if (folder.EnumerateFiles("*.slnx").Any())
            {
                return folder.FullName;
            }
        }
        return AppContext.BaseDirectory;
    }
}
