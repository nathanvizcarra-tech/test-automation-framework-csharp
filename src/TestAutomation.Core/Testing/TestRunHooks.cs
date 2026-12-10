using NUnit.Framework;
using TestAutomation.Core.Drivers;
using TestAutomation.Core.Mobile;

namespace TestAutomation.Core.Testing;

/// <summary>
/// Closes what is still open when the run ends. Each test project derives one <c>[SetUpFixture]</c> from it, in the
/// namespace that holds all of its tests.
/// </summary>
public abstract class TestRunHooks
{
    [OneTimeTearDown]
    public static void CloseEverything()
    {
        MobileDriverPool.Instance.QuitAll();
        AppiumServer.StopLocalService();
        WebDriverPool.Instance.QuitAll();
    }
}
