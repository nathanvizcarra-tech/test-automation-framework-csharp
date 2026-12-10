using System.Text.Json.Nodes;
using RestSharp;
using RestSharp.Authenticators;
using TestAutomation.Core.Entities;
using TestAutomation.Core.Helpers;

namespace TestAutomation.Core.Mobile;

/// <summary>The REST API of the Kobiton device cloud. Credentials are read from <c>Resources/kobiton/Credential.json</c>.</summary>
public sealed class Kobiton : IDisposable
{
    private static readonly LogHelper Logger = LogHelper.For<Kobiton>();

    private readonly RestClient _client;

    public Kobiton()
    {
        JsonObject credential = JsonHelper.ReadObject(Constants.KobitonCredentialPath);
        _client = new RestClient(new RestClientOptions("https://api.kobiton.com")
        {
            Authenticator = new HttpBasicAuthenticator(
                credential["username"]!.GetValue<string>(), credential["apiKey"]!.GetValue<string>()),
        });
    }

    /// <summary>An online device of the platform, one of the own organisation if possible.</summary>
    public DeviceInfo GetDevice(string platform)
    {
        var request = new RestRequest("v1/devices").AddQueryParameter("isOnline", "true").AddQueryParameter("isHidden", "false");
        if (platform.Equals(Constants.Android, StringComparison.OrdinalIgnoreCase))
        {
            request.AddQueryParameter("isBooked", "false");
        }
        RestResponse response = _client.ExecuteGet(request);
        if (!response.IsSuccessful)
        {
            Logger.Fail($"Kobiton did not list its devices: HTTP {(int)response.StatusCode} {response.ErrorMessage}");
        }
        DeviceInfo? device = ParseDevices(response.Content!)
            .Where(candidate => candidate.PlatformName.Equals(platform, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(candidate => candidate.IsMyOrg)
            .FirstOrDefault();
        if (device == null)
        {
            Logger.Fail($"No {platform} device is online at Kobiton");
        }
        Logger.Info("Using {Device:l}", device.DeviceName);
        return device;
    }

    public void TerminateSession(string sessionId)
    {
        RestResponse response = _client.ExecutePost(new RestRequest($"v2/sessions/{sessionId}/terminate"));
        // 400: the session has already ended
        if ((int)response.StatusCode is not (200 or 400))
        {
            Logger.Fail($"Kobiton did not end session {sessionId}: HTTP {(int)response.StatusCode}");
        }
    }

    public void Dispose() => _client.Dispose();

    internal static IEnumerable<DeviceInfo> ParseDevices(string json) =>
        from device in JsonNode.Parse(json)!["favoriteDevices"]!.AsArray()
        let platform = device["platformName"]!.GetValue<string>()
        select new DeviceInfo(
            DeviceName: device["deviceName"]!.GetValue<string>(),
            PlatformName: platform,
            PlatformVersion: device["platformVersion"]!.GetValue<string>(),
            BrowserName: platform == Constants.IOS ? "safari" : "chrome",
            Udid: device["udid"]!.GetValue<string>(),
            IsCloud: device["isCloud"]!.GetValue<bool>(),
            IsMyOrg: device["isMyOrg"]!.GetValue<bool>());
}
