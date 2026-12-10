using NUnit.Framework;
using TestAutomation.Core.Helpers;
using TestAutomation.Core.Testing;
using TestAutomation.Tests.Services;

namespace TestAutomation.Tests.TestCases.Sample;

/// <summary>Sample Excel-driven API test.</summary>
[Category("SampleApi")]
public sealed class TS_T1_SAMPLE_API_STATUS_001_VerifyBaseUrlReturnsExpectedStatus : BaseTest
{
    protected override bool IsApiTest => true;

    [ExcelData, RetryFailed]
    public void TC_T1_SAMPLE_API_STATUS_001_VerifyBaseUrlReturnsExpectedStatus(IReadOnlyDictionary<string, string> data)
    {
        using var service = new SampleApiServices(Profile(Constants.ApiBaseUrl));
        Assert.That((int)service.GetResource(data["path"]).StatusCode, Is.EqualTo(int.Parse(data["expectedStatus"])),
            $"Status of {data["path"]}");
    }
}
