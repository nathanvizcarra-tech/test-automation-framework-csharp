namespace TestAutomation.Core.Helpers;

public static class HttpHelper
{
    private static readonly LogHelper Logger = LogHelper.For(typeof(HttpHelper));
    private static readonly HttpClient Client = new(new SocketsHttpHandler { UseCookies = false })
    {
        Timeout = TimeSpan.FromSeconds(Constants.Timeout60S),
    };

    /// <summary>True when the URL answers HTTP 200.</summary>
    public static bool IsLinkActive(string url, string method)
    {
        try
        {
            using var request = new HttpRequestMessage(new HttpMethod(method), url);
            using HttpResponseMessage response = Client.Send(request, HttpCompletionOption.ResponseHeadersRead);
            int status = (int)response.StatusCode;
            if (status != 200)
            {
                Logger.Info("{Method:l} {Url:l} returned HTTP {Status}", method, url, status);
            }
            return status == 200;
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException)
        {
            Logger.Info("{Method:l} {Url:l} failed: {Error:l}", method, url, e.Message);
            return false;
        }
    }

    public static void SaveFile(string url, string path, string? cookie = null)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            if (!string.IsNullOrEmpty(cookie))
            {
                request.Headers.Add("Cookie", cookie);
            }
            using HttpResponseMessage response = Client.Send(request, HttpCompletionOption.ResponseHeadersRead);
            response.EnsureSuccessStatusCode();
            using Stream body = response.Content.ReadAsStream();
            using FileStream file = File.Create(path);
            body.CopyTo(file);
            Logger.Info("Saved {Url:l} to {Path:l}", url, path);
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or IOException)
        {
            Logger.Fail($"Download of {url} failed: {e.Message}");
        }
    }

    /// <summary>Scheme and host, e.g. <c>https://example.com</c>.</summary>
    public static string GetDomainNameFromUrl(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out Uri? uri) || uri.Host.Length == 0)
        {
            Logger.Fail($"Invalid URL: {url}");
        }
        return $"{uri.Scheme}://{uri.Host}";
    }
}
