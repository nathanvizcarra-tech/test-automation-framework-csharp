using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace TestAutomation.Core.Helpers;

public static class JsonHelper
{
    private static readonly JsonSerializerOptions Indented = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private static readonly JsonDocumentOptions ReadOptions = new()
    {
        CommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    public static JsonObject ReadObject(string path) => Read(path).AsObject();

    public static JsonArray ReadArray(string path) => Read(path).AsArray();

    public static void WriteToFile(JsonNode json, string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        File.WriteAllText(path, json.ToJsonString(Indented));
    }

    /// <summary>
    /// Every difference between two JSON values; empty when they match. The order of array elements is ignored.
    /// Use as <c>Assert.That(JsonHelper.Compare(actual, expected), Is.Empty)</c>.
    /// </summary>
    public static List<string> Compare(JsonNode? actual, JsonNode? expected)
    {
        var differences = new List<string>();
        Compare(actual, expected, "$", differences);
        return differences;
    }

    private static JsonNode Read(string path) =>
        JsonNode.Parse(File.ReadAllText(path), documentOptions: ReadOptions)
        ?? throw new InvalidDataException($"{path} holds only 'null'");

    private static void Compare(JsonNode? actual, JsonNode? expected, string path, List<string> differences)
    {
        switch (actual, expected)
        {
            case (JsonObject a, JsonObject e):
                CompareObjects(a, e, path, differences);
                break;
            case (JsonArray a, JsonArray e):
                CompareArrays(a, e, path, differences);
                break;
            default:
                if (!JsonNode.DeepEquals(actual, expected))
                {
                    differences.Add($"{path}: actual {Show(actual)}, expected {Show(expected)}");
                }
                break;
        }
    }

    private static void CompareObjects(JsonObject actual, JsonObject expected, string path, List<string> differences)
    {
        foreach ((string key, JsonNode? value) in actual)
        {
            if (expected.TryGetPropertyValue(key, out JsonNode? expectedValue))
            {
                Compare(value, expectedValue, $"{path}.{key}", differences);
            }
            else
            {
                differences.Add($"{path}.{key}: not in the expected JSON");
            }
        }
        differences.AddRange(expected.Where(field => !actual.ContainsKey(field.Key))
            .Select(field => $"{path}.{field.Key}: missing from the actual JSON"));
    }

    private static void CompareArrays(JsonArray actual, JsonArray expected, string path, List<string> differences)
    {
        if (actual.Count != expected.Count)
        {
            differences.Add($"{path}: actual size {actual.Count}, expected size {expected.Count}");
            return;
        }
        List<JsonNode?> unmatched = [.. expected];
        for (int i = 0; i < actual.Count; i++)
        {
            int match = unmatched.FindIndex(candidate => Compare(actual[i], candidate).Count == 0);
            if (match >= 0)
            {
                unmatched.RemoveAt(match);
            }
            else
            {
                differences.Add($"{path}[{i}]: no matching element in the expected array for {Show(actual[i])}");
            }
        }
    }

    private static string Show(JsonNode? node) => node?.ToJsonString() ?? "null";
}
