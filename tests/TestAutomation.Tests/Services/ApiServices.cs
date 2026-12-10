using System.Text;
using System.Text.Json.Nodes;
using NUnit.Framework;
using RestSharp;
using RestSharp.Authenticators;
using TestAutomation.Core.Entities;
using TestAutomation.Core.Helpers;
using TestAutomation.Core.WebServices;

namespace TestAutomation.Tests.Services;

/// <summary>
/// Generic REST helpers. Create one subclass per service under test (see <see cref="PostsApiServices"/>) and keep
/// its endpoints there.
/// </summary>
public abstract class ApiServices(string baseUrl) : WebServicesBase(baseUrl)
{
    // ---- Signing in ----

    /// <summary>Signs in with user name and password. Adjust the property names to your authentication service.</summary>
    public string GetToken(EnvironmentInfo environment)
    {
        RestRequest request = new RestRequest(environment.AuthUrl, Method.Post).AddJsonBody(new Dictionary<string, string>
        {
            ["username"] = environment.Username,
            ["password"] = environment.Password,
            ["clientId"] = environment.ClientId,
        });
        JsonNode json = SignIn(request);
        return (json["tokens"]?["idToken"] ?? json["idToken"])?.GetValue<string>()
               ?? throw new AssertionException("The sign-in answer holds no idToken");
    }

    /// <summary>Client-credentials sign-in with basic authentication.</summary>
    public string GetTokenBasicAuth(EnvironmentInfo environment)
    {
        RestRequest request = new RestRequest(environment.AuthUrl, Method.Post)
            .AddJsonBody(new Dictionary<string, string> { ["grant_type"] = "client_credentials" });
        request.Authenticator = new HttpBasicAuthenticator(environment.Username, environment.Password);
        return SignIn(request)["access_token"]?.GetValue<string>()
               ?? throw new AssertionException("The sign-in answer holds no access_token");
    }

    public static Dictionary<string, string> AuthorizationHeaders(string token) => new() { ["Authorization"] = $"Bearer {token}" };

    /// <param name="profileKey">Profile key that holds the API key.</param>
    public static Dictionary<string, string> ApiKeyHeaders(string profileKey) =>
        new() { ["x-api-key"] = ParameterHelper.GetRequired(profileKey) };

    /// <summary>The claims of a JSON Web Token. The signature is not checked.</summary>
    public static JsonObject DecodeTokenBody(string token)
    {
        string body = token.Split('.')[1].Replace('-', '+').Replace('_', '/');
        body = body.PadRight((body.Length + 3) / 4 * 4, '=');
        return JsonNode.Parse(Encoding.UTF8.GetString(Convert.FromBase64String(body)))!.AsObject();
    }

    // ---- Requests ----

    protected RestResponse SendGet(
        string path, IDictionary<string, string>? query = null, IDictionary<string, string>? headers = null) =>
        Send(Create(Method.Get, path, query, headers));

    /// <param name="path">Path below the base URL.</param>
    /// <param name="body">An object to send as JSON, or text that already is JSON.</param>
    /// <param name="query">Query parameters.</param>
    /// <param name="headers">Extra headers.</param>
    protected RestResponse SendPost(
        string path, object body, IDictionary<string, string>? query = null, IDictionary<string, string>? headers = null) =>
        Send(WithJson(Create(Method.Post, path, query, headers), body));

    protected RestResponse SendPut(
        string path, object body, IDictionary<string, string>? query = null, IDictionary<string, string>? headers = null) =>
        Send(WithJson(Create(Method.Put, path, query, headers), body));

    protected RestResponse SendDelete(
        string path, object? body = null, IDictionary<string, string>? query = null, IDictionary<string, string>? headers = null)
    {
        RestRequest request = Create(Method.Delete, path, query, headers);
        return Send(body == null ? request : WithJson(request, body));
    }

    /// <summary>Sends a multipart form; a <see cref="FileInfo"/> value is uploaded as a file.</summary>
    protected RestResponse SendPostForm(
        string path, IDictionary<string, object> form, IDictionary<string, string>? headers = null)
    {
        RestRequest request = Create(Method.Post, path, null, headers);
        request.AlwaysMultipartFormData = true;
        foreach ((string name, object value) in form)
        {
            if (value is FileInfo file)
            {
                request.AddFile(name, file.FullName);
            }
            else
            {
                request.AddParameter(name, value.ToString());
            }
        }
        return Send(request);
    }

    private static RestRequest Create(
        Method method, string path, IDictionary<string, string>? query, IDictionary<string, string>? headers)
    {
        var request = new RestRequest(path, method);
        foreach ((string name, string value) in query ?? new Dictionary<string, string>())
        {
            request.AddQueryParameter(name, value);
        }
        foreach ((string name, string value) in headers ?? new Dictionary<string, string>())
        {
            request.AddHeader(name, value);
        }
        return request;
    }

    private static RestRequest WithJson(RestRequest request, object body) =>
        body is string json ? request.AddStringBody(json, ContentType.Json) : request.AddJsonBody(body);

    private JsonNode SignIn(RestRequest request)
    {
        RestResponse response = Send(request);
        Assert.That((int)response.StatusCode, Is.EqualTo(200), "Status of the sign-in request");
        return response.Json();
    }
}
