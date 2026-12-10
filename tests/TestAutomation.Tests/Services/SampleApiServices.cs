using RestSharp;

namespace TestAutomation.Tests.Services;

/// <summary>Sample service. Add one class like this per API you test and keep its endpoints there.</summary>
public sealed class SampleApiServices(string baseUrl) : ApiServices(baseUrl)
{
    public RestResponse GetResource(string path) => SendGet(path);
}
