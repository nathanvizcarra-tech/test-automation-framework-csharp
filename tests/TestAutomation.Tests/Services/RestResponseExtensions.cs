using System.Text.Json.Nodes;
using RestSharp;

namespace TestAutomation.Tests.Services;

public static class RestResponseExtensions
{
    /// <summary>The body as JSON, e.g. <c>response.Json()["id"]!.GetValue&lt;int&gt;()</c>.</summary>
    public static JsonNode Json(this RestResponse response) =>
        JsonNode.Parse(response.Content ?? "") ?? throw new InvalidDataException("The answer is 'null'");
}
