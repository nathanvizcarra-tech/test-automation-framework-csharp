using NUnit.Framework;
using TestAutomation.Core.Testing;
using TestAutomation.Tests.PageObjects.Demo;

namespace TestAutomation.Tests.TestCases.Demo;

/// <summary>Demo UI test: waits for content that appears later.</summary>
[Category("DemoWeb")]
public sealed class DynamicLoadingTest : WebBaseTest
{
    private readonly DynamicLoadingPage _dynamicLoadingPage = new();

    [RetryFailed]
    [TestCase(1, Description = "The element is on the page but hidden")]
    [TestCase(2, Description = "The element is added to the page after loading")]
    public void TextAppearsAfterLoading(int example)
    {
        NavigateToUrl($"{Profile(BaseUrl)}/dynamic_loading/{example}");
        Assert.That(_dynamicLoadingPage.Start().WaitForResultText(), Is.EqualTo("Hello World!"));
    }
}
