using OpenQA.Selenium;
using TestAutomation.Core.Mobile;
using TestAutomation.Core.Pages;

namespace TestAutomation.Core.Testing;

/// <summary>Base class of tests of a native Android or iOS app.</summary>
public abstract class MobileNativeBaseTest : MobileBaseTest
{
    private const string NativeContext = "NATIVE_APP";

    protected override void InitPages()
    {
        ActivateApp();
        // A session reused from an earlier test may still be in a web view
        if (MobileDriver.Context != NativeContext)
        {
            MobileDriver.Context = NativeContext;
        }
        InitPagesOfType<NativeBasePage>(page => page.Init(MobileDriver));
    }

    /// <summary>Closes the app too, so that the next test starts from its first screen.</summary>
    protected override void EndSession()
    {
        TerminateApp();
        base.EndSession();
    }

    protected void RestartApplication()
    {
        TerminateApp();
        ActivateApp();
    }
}
