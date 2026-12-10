using System.Text.Json.Nodes;

namespace TestAutomation.Core.Helpers;

/// <summary>Reads translation files: one JSON object per language.</summary>
public static class LanguageHelper
{
    private static readonly LogHelper Logger = LogHelper.For(typeof(LanguageHelper));

    /// <param name="pathTemplate">Path below <c>Resources</c>, with <c>{0}</c> for the language code.</param>
    /// <param name="languageCode">For example <c>fr-FR</c>. Falls back to <c>en-US</c> when there is no such file.</param>
    public static JsonObject GetTranslations(string pathTemplate, string languageCode)
    {
        string path = PathFor(pathTemplate, languageCode);
        if (!File.Exists(path) && languageCode != Constants.DefaultLanguage)
        {
            Logger.Info("No translations at {Path:l}; using {Default:l}", path, Constants.DefaultLanguage);
            path = PathFor(pathTemplate, Constants.DefaultLanguage);
        }
        return JsonHelper.ReadObject(path);
    }

    public static Dictionary<string, string> GetTranslationsAsString(string pathTemplate, string languageCode) =>
        GetTranslations(pathTemplate, languageCode).ToDictionary(entry => entry.Key, entry => entry.Value?.ToString() ?? "");

    private static string PathFor(string pathTemplate, string languageCode) =>
        FileUtils.GetResourcePath(string.Format(pathTemplate, languageCode));
}
