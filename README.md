# Test Automation Framework for C#: Selenium · Appium · RestSharp · NUnit

[![CI](https://github.com/nathanvizcarra-tech/test-automation-framework-csharp/actions/workflows/ci.yml/badge.svg)](https://github.com/nathanvizcarra-tech/test-automation-framework-csharp/actions/workflows/ci.yml)

A C#/.NET port of the Java [test-automation-framework](https://github.com/nathanvizcarra-tech/test-automation-framework). It covers web, mobile and API tests, with the
same structure and concepts.

> **Status:** the unit, API demo and web demo (headless Chrome) suites run in GitHub Actions. The sample and
> cross-browser suites and the mobile, Kobiton, ReportPortal and Jenkins parts compile or are written, but have not
> been run yet.

## Quick start

You need the **.NET 10 SDK**, and a browser for the web suites. Run these in the folder of this README.

| What | Command |
|---|---|
| Build | `dotnet build` |
| Unit tests (offline) | `dotnet test` |
| API demo | `dotnet test -s tests/TestAutomation.Tests/Suites/demo-api.runsettings` |
| Web demo | `dotnet test -s tests/TestAutomation.Tests/Suites/demo-web.runsettings` |
| Web demo in Edge (PowerShell) | `$env:AUTOMATION_browserName='edge (headless)'`, then the command above |

Add `--logger trx` for a result file. Logs go to `test-output/automation.log`.

## Settings

Later sources win:

1. `appsettings.json`: defaults, with a comment for each setting
2. `appsettings.{profile}.json`: `demo`, `staging` or `production`
3. environment variables with the prefix `AUTOMATION_`, e.g. `AUTOMATION_seleniumServer=http://localhost:4444`
4. `TestRunParameters` in the suite's `.runsettings` file

Keep secrets in environment variables. `Resources/kobiton/Credential.json` and
`Resources/data/google-sheet-credentials.json` are git-ignored. AWS and device variables have the same names as in Java.

## How the Java pieces map to C#

| Java | C# |
|---|---|
| Maven, `pom.xml` | `TestAutomation.slnx`, `*.csproj`; versions in `Directory.Packages.props` |
| `src/main/java` | `src/TestAutomation.Core` |
| `src/test/java`, `src/test/resources` | `tests/TestAutomation.Tests`, its `Resources` folder |
| `profiles/*.properties` | `appsettings.json`, `appsettings.{profile}.json` |
| `-Dname=value` | `AUTOMATION_name` environment variable |
| TestNG suite XML, `-DsuiteXmlFile=` | `Suites/*.runsettings`, `dotnet test -s` (tests are chosen by `[Category]`) |
| `@Test`, `@DataProvider` | `[Test]`, `[TestCase]` |
| `excelData` provider | `[ExcelData]` |
| `@BeforeMethod`, `@AfterMethod` | `[SetUp]`, `[TearDown]` in `AbstractBaseTest` |
| `@AfterSuite` | `TestRunHooks`, `TestRunSetup` |
| Retry listener and `AnnotationTransformer` | `[RetryFailed]` on each test, with the same `maxRetry` setting |
| `parallel="classes" thread-count` | `[Parallelizable]`, `NumberOfTestWorkers` |
| `SoftAssert` | `Assert.EnterMultipleScope()` |
| `WebDriverPool`, `MobileDriverPool` | same names, in `Drivers` and `Mobile` |
| `BaseTest`, `MobileBaseTest`, `MobileNativeBaseTest` | same names, in `Testing` |
| `AbstractBasePage`, `BasePage`, `MobileBasePage`, `NativeBasePage` | same names, in `Pages`; shared waits are in `PageBase` |
| `@FindBy`, `PageFactory` | `[FindBy]`, `PageFactory` (own code: Selenium for .NET no longer has them) |
| REST Assured | RestSharp, through `WebServicesBase` and `ApiServices` |
| Logback | Serilog, through `LogHelper` |
| ReportPortal TestNG listener | ReportPortal VSTest logger |
| Apache POI | ClosedXML |
| `*.JenkinsFile` (three) | one `Jenkinsfile`, for web and API |

### Example

```csharp
public sealed class LoginPage : BasePage
{
    [FindBy(Id = "username")]
    private IWebElement TxtUsername { get; set; } = null!;
    // ...
}

[Category("DemoWeb")]
public sealed class LoginTest : WebBaseTest
{
    private readonly LoginPage _loginPage = new(); // initialised before each test

    [RetryFailed]
    [TestCase("wronguser", "SuperSecretPassword!", "Your username is invalid!")]
    public void InvalidCredentialsShowError(string username, string password, string expectedError)
    {
        NavigateToUrl(Profile(BaseUrl) + "/login");
        _loginPage.LoginAs(username, password);
        Assert.That(_loginPage.GetFlashMessage(), Is.EqualTo(expectedError));
    }
}
```

## Differences from the Java version

**Behaviour**

- Environment variables and suite parameters override the profile.
- Generated passwords, tokens, and API headers and bodies are not logged.
- Whole numbers in Excel are read as `200`, not `200.0`.
- PDF comparison checks text and structure, not pixels.
- `WaitForElementNotStale` waits until the element can be used; the Java method waited until it was stale.
- Native app ids use `[FindBy(MobileId = ...)]`; `Id` is for web pages.
- Kobiton options carry the `kobiton:` prefix, and its HTTPS certificate is always checked.

**Not ported:** the `report.txt` file with the ReportPortal launch URL, the Teams message and mobile job in Jenkins,
POP3 mail, and starting Appium in a command window.

**Bugs in the Java code that are fixed here**

- `ImageUtils`: differences added up across comparisons.
- `startSecondaryApp`: compared the app name where the run type was meant.
- `swipeToTopAndroid`: swiped towards the bottom.
- `TableBase.getNumberOfCols`: used a list that was never filled. The row selector `tr[jsonData-row-id]` is now `tr[data-row-id]`.
- `switchToWindowUrl`: went one window too far.
- `selectOptionByValue`: selected by visible text.
- `convertMonthToNumber`: returned 0 for January.

## ReportPortal

Fill in `tests/TestAutomation.Tests/ReportPortal.json`, set `enabled` to `true`, put the API key in the
environment variable `ReportPortal_Server_ApiKey`, and add `--logger ReportPortal` to `dotnet test`.

## Troubleshooting

**"No test is available" or "Failed to load extensions from file … NUnit3.TestAdapter.dll" on Windows 11.**
Smart App Control blocks DLLs it does not trust. Event 3077 in the *CodeIntegrity/Operational* log names the file.
Run the tests on a machine without Smart App Control, in CI or on Linux. Turning Smart App Control off lowers the
protection of the whole PC, so read Microsoft's current guidance first.

`Directory.Build.targets` leaves out the optional AWS SDK code analyzers, because the same feature blocked them during the build.

## License

[MIT](LICENSE)
