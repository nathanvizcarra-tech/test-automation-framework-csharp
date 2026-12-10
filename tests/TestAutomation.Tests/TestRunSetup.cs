using NUnit.Framework;
using TestAutomation.Core.Drivers;
using TestAutomation.Core.Testing;
using TestAutomation.Tests.Support;

namespace TestAutomation.Tests;

/// <summary>Runs once before the first and after the last test.</summary>
[SetUpFixture]
public sealed class TestRunSetup : TestRunHooks
{
    [OneTimeSetUp]
    public static void RegisterListeners() => WebDriverPool.Instance.AddListener(new WebDriverEventListener());
}
