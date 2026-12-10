using RestSharp;
using TestAutomation.Core.Helpers;

namespace TestAutomation.Core.WebServices;

/// <summary>A REST client for one service under test. Logs each call without headers or bodies, which can hold secrets.</summary>
public abstract class WebServicesBase : IDisposable
{
    private readonly RestClient _client;

    protected WebServicesBase(string baseUrl)
    {
        Logger = LogHelper.For(GetType());
        var options = new RestClientOptions(baseUrl) { Timeout = TimeSpan.FromSeconds(Constants.Timeout60S) };
        if (ParameterHelper.GetBool(Constants.RelaxedHttpsValidation))
        {
            // Only for test environments with self-signed certificates
            options.RemoteCertificateValidationCallback = (_, _, _, _) => true;
        }
        _client = new RestClient(options);
    }

    protected LogHelper Logger { get; }

    public void Dispose()
    {
        _client.Dispose();
        GC.SuppressFinalize(this);
    }

    /// <summary>Sends the request and returns any HTTP answer; throws only when there is none.</summary>
    protected RestResponse Send(RestRequest request)
    {
        RestResponse response = _client.Execute(request);
        Logger.Info("{Method} {Path:l} -> {Status}", request.Method, _client.BuildUri(request).AbsolutePath, (int)response.StatusCode);
        if (response.StatusCode == 0)
        {
            throw new HttpRequestException($"No answer to {request.Method} {request.Resource}", response.ErrorException);
        }
        return response;
    }
}
