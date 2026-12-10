using System.Globalization;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace TestAutomation.Core.Helpers;

public enum UrlMatch
{
    Anywhere,
    StartsWith,
    EndsWith,
    MatchAll,
}

public static partial class StringUtils
{
    public const string FlexibleSection = "{}";

    private const string Digits = "0123456789";
    private const string LowerCase = "abcdefghijklmnopqrstuvwxyz";
    private const string UpperCase = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
    private const string Special = "!@#$%^&*()_+";
    private const string NonBreakingSpace = " ";

    // ---- E-mail addresses, passwords and random data ----

    public static string GenerateEmail(string email) => GenerateEmailAliasAddress(email, RandomString(10));

    /// <summary><c>user@host</c> becomes <c>user+suffix@host</c>.</summary>
    public static string GenerateEmailAliasAddress(string emailAddress, string suffix)
    {
        string[] parts = emailAddress.Split('@');
        return $"{parts[0]}+{suffix}@{parts[1]}";
    }

    public static string RandomEmail(string userEmail, string emailDomain, long number) => $"{userEmail}{number}{emailDomain}";

    /// <summary>A password with at least two lower-case, upper-case, digit and special characters each.</summary>
    public static string GenerateRandomPassword(int length)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(length, 8);
        char[] password =
        [
            .. RandomNumberGenerator.GetItems<char>(LowerCase, 2),
            .. RandomNumberGenerator.GetItems<char>(UpperCase, 2),
            .. RandomNumberGenerator.GetItems<char>(Digits, 2),
            .. RandomNumberGenerator.GetItems<char>(Special, 2),
            .. RandomNumberGenerator.GetItems<char>(LowerCase + UpperCase + Digits + Special, length - 8),
        ];
        RandomNumberGenerator.Shuffle(password.AsSpan());
        return new string(password);
    }

    public static string RandomString(int count) => RandomNumberGenerator.GetString(Digits + LowerCase + UpperCase, count);

    public static string RandomNumeric(int count) => RandomNumberGenerator.GetString(Digits, count);

    public static string RandomAlphabetic(int count) => RandomNumberGenerator.GetString(LowerCase + UpperCase, count);

    /// <summary>Ten digits; no digit of the area code is above 7.</summary>
    public static string GenerateRandomPhoneNumberString()
    {
        int area = (RandomNumberGenerator.GetInt32(7) + 1) * 100
                   + RandomNumberGenerator.GetInt32(8) * 10
                   + RandomNumberGenerator.GetInt32(8);
        return $"{area:000}{RandomNumberGenerator.GetInt32(743):000}{RandomNumberGenerator.GetInt32(10000):0000}";
    }

    public static string GetRandomElementFromList(IReadOnlyList<string> list) =>
        list[RandomNumberGenerator.GetInt32(list.Count)].Trim();

    public static string GetRandomElementFromListExcluding(IEnumerable<string> list, params string[] excluded)
    {
        HashSet<string> unwanted = [.. excluded.Select(item => item.Trim())];
        List<string> candidates = [.. list.Where(item => !unwanted.Contains(item.Trim()))];
        return candidates.Count > 0
            ? GetRandomElementFromList(candidates)
            : throw new ArgumentException("No elements available after filtering.");
    }

    /// <summary><paramref name="totalItems"/> different elements in random order.</summary>
    public static List<string> GetRandomElementsFromList(IEnumerable<string> input, int totalItems)
    {
        string[] items = [.. input];
        if (items.Length == 0)
        {
            return [];
        }
        ArgumentOutOfRangeException.ThrowIfGreaterThan(totalItems, items.Length);
        RandomNumberGenerator.Shuffle(items.AsSpan());
        return [.. items.Take(totalItems)];
    }

    // ---- Lists ----

    /// <summary>Splits on a regular-expression delimiter, dropping one space on either side of it.</summary>
    public static List<string> ConvertToList(string input, string delimiter = "\\r?\\n") =>
        input.Length == 0 ? [] : [.. Regex.Split(input, $"\\s?(?:{delimiter})\\s?")];

    /// <summary>Every non-empty subset, keeping the original order inside each subset.</summary>
    public static List<List<string>> GenerateCombinations(IReadOnlyList<string> elements)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan(elements.Count, 20);
        var combinations = new List<List<string>>();
        for (int mask = 1; mask < 1 << elements.Count; mask++)
        {
            combinations.Add([.. elements.Where((_, i) => (mask & (1 << (elements.Count - 1 - i))) != 0)]);
        }
        return combinations;
    }

    public static List<string> SortAscendingIgnoreCase(IEnumerable<string> input) =>
        [.. input.Order(StringComparer.OrdinalIgnoreCase)];

    public static List<string> SortDescendingIgnoreCase(IEnumerable<string> input) =>
        [.. input.OrderDescending(StringComparer.OrdinalIgnoreCase)];

    // ---- Numbers inside text ----

    public static string ConvertStringToDecimalNumber(string number, int decimals) =>
        decimal.Parse(number, NumberStyles.Float, CultureInfo.InvariantCulture)
            .ToString($"F{decimals}", CultureInfo.InvariantCulture);

    public static string ConvertStringTo2DigitNumber(string number) => ConvertStringToDecimalNumber(number, 2);

    /// <summary>The first whole number in the text.</summary>
    public static int ConvertStringToInteger(string input)
    {
        Match match = DigitsRegex().Match(input);
        return match.Success
            ? int.Parse(match.Value, CultureInfo.InvariantCulture)
            : throw new ArgumentException("No digits found in the input string");
    }

    public static string RemoveNonNumberCharsFromString(string input) => Regex.Replace(input, "[^0-9]", "");

    public static string RemoveNonNumberCharsExceptDot(string input) => Regex.Replace(input, "[^0-9.]", "");

    /// <summary>The first number in the text, with its decimals, or an empty string.</summary>
    public static string ExtractNumericValue(string price) => DecimalRegex().Match(price).Value;

    /// <summary>Like <see cref="ExtractNumericValue"/>, but returns the input when it holds no number.</summary>
    public static string RemoveCurrencySymbol(string price) =>
        DecimalRegex().Match(price) is { Success: true } match ? match.Value : price;

    public static double TryParseDouble(string? text) =>
        double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double value) ? value : 0;

    /// <summary>Parses text such as <c>12</c> or <c>12.0</c>, dropping any decimals.</summary>
    public static int ParseInt(string value) => (int)double.Parse(value, NumberStyles.Float, CultureInfo.InvariantCulture);

    public static int ParseIntOrZero(string? value) => (int)TryParseDouble(value);

    /// <summary>Writes <c>12.0</c> as <c>12</c>; text that is not a number is returned trimmed.</summary>
    public static string FormatNumberString(string? value)
    {
        string text = value?.Trim() ?? "";
        return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double number)
            ? number.ToString(CultureInfo.InvariantCulture)
            : text;
    }

    public static bool StartsWithNumberAndNotEndsWithNumber(string? text) =>
        !string.IsNullOrEmpty(text) && Regex.IsMatch(text, "^[0-9]+\\s+[A-Za-z ]+$");

    // ---- XPath and UiAutomator expressions ----

    /// <summary>Quotes a value for use in XPath, whichever quotes it contains.</summary>
    public static string XpathExpression(string value)
    {
        if (!value.Contains('\''))
        {
            return $"'{value}'";
        }
        return value.Contains('"') ? $"concat('{value.Replace("'", "',\"'\",'")}')" : $"\"{value}\"";
    }

    /// <summary>XPath condition matching elements that have all the given CSS classes.</summary>
    public static string ContainsClass(params string[] classNames) =>
        string.Join(" and ", classNames.Select(name => $"contains(concat(' ', normalize-space(@class), ' '), ' {name} ')"));

    public static string ScrollToId(string id) => ScrollIntoView($"resourceIdMatches(\"{id}\")");

    public static string ScrollToVisibleText(string text, bool isExact = false) =>
        ScrollIntoView($"{(isExact ? "text" : "textContains")}(\"{text}\")");

    public static string ScrollToIdAndText(string id, string text) =>
        ScrollIntoView($"resourceIdMatches(\"{id}\").text(\"{text}\")");

    public static string ScrollToIdChildText(string id, string text) =>
        ScrollIntoView($"resourceIdMatches(\"{id}\").childSelector(text(\"{text}\"))");

    public static string ScrollToIdHorizontalChildText(string id, string text) =>
        $"new UiScrollable(new UiSelector().resourceIdMatches(\"{id}\").scrollable(true)).setAsHorizontalList()"
        + $".scrollIntoView(new UiSelector().text(\"{text}\"))";

    public static string ScrollForward() =>
        "new UiScrollable(new UiSelector().scrollable(true).instance(0)).scrollToEnd(2)";

    public static string ScrollForward(bool isVertical, int steps) =>
        $"new UiScrollable(new UiSelector().scrollable(true)).setAs{(isVertical ? "Vertical" : "Horizontal")}List().scrollToEnd({steps})";

    private static string ScrollIntoView(string selector) =>
        $"new UiScrollable(new UiSelector().scrollable(true)).scrollIntoView(new UiSelector().{selector})";

    // ---- Text ----

    /// <summary>Trims the text and turns every run of white space into one space.</summary>
    public static string NormalizeSpace(string? text) => Regex.Replace(text ?? "", "\\s+", " ").Trim();

    public static string RemoveSpecialCharacters(string text) => Regex.Replace(text, "[^a-zA-Z0-9]", "");

    public static string RemoveHtmlTags(string text) => Regex.Replace(text, "<[^>]*>", "");

    /// <summary>iOS labels use non-breaking spaces.</summary>
    public static string ConvertSpaceIos(string text) => text.Replace(" ", NonBreakingSpace);

    public static int CountSubstringOccurrences(string text, string substring) =>
        substring.Length == 0 ? 0 : text.Split(substring).Length - 1;

    public static string? SubstringBetween(string? text, string open, string close)
    {
        int start = text?.IndexOf(open, StringComparison.Ordinal) ?? -1;
        if (start < 0)
        {
            return null;
        }
        start += open.Length;
        int end = text!.IndexOf(close, start, StringComparison.Ordinal);
        return end < 0 ? null : text[start..end];
    }

    public static string ExtractSubstringAfter(string pattern, string input)
    {
        int index = input.IndexOf(pattern, StringComparison.Ordinal);
        return index < 0 ? "" : input[(index + pattern.Length)..].Trim();
    }

    public static string CapitalizeFirstLetter(string text) =>
        text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text[1..];

    /// <summary>Capitalises every word and lower-cases the rest of it.</summary>
    public static string CapitalizeFirstLetters(string sentence) =>
        string.Join(' ', sentence.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
            .Select(word => CapitalizeFirstLetter(word.ToLowerInvariant())));

    public static bool ParseBoolean(string? value) => value?.ToLowerInvariant() is "yes" or "y" or "true";

    public static string BooleanToYesNo(bool value) => value ? "Yes" : "No";

    public static string BooleanToCheckboxState(bool value) => value ? "[✔] Checked" : "[ ] Unchecked";

    /// <summary><c>rgb(255, 0, 10)</c> or <c>rgba(255, 0, 10, 1)</c> becomes <c>#ff000a</c>.</summary>
    public static string ConvertRgbToHex(string color)
    {
        int[] rgb = [.. DigitsRegex().Matches(color).Take(3).Select(m => int.Parse(m.Value, CultureInfo.InvariantCulture))];
        return $"#{rgb[0]:x2}{rgb[1]:x2}{rgb[2]:x2}";
    }

    /// <summary>Replaces each <c>{trans_key:name}</c> with its translation.</summary>
    public static string ProcessParameter(
        string input, IReadOnlyDictionary<string, string> translations, Func<string, string>? transform = null) =>
        TranslationKeyRegex().Replace(input, match =>
        {
            string key = match.Groups[1].Value;
            return translations.TryGetValue(key, out string? value)
                ? transform?.Invoke(value) ?? value
                : throw new ArgumentException($"Cannot find property: {key}");
        });

    // ---- URLs ----

    /// <summary>Replaces every match of a regular expression in the URL, e.g. <c>staging</c> with <c>www</c>.</summary>
    public static string UpdateUrlBaseEnv(string baseUrl, string regex, string replacement) =>
        Regex.Replace(baseUrl, regex, replacement);

    /// <summary><c>Hello, World!</c> becomes <c>hello-world</c>.</summary>
    public static string ConvertStringToUrlPath(string text) =>
        Regex.Replace(Regex.Replace(text, "[^a-zA-Z0-9 ]", ""), "\\s+", "-").ToLowerInvariant();

    /// <summary>The language in URLs such as <c>https://example.com/en-US/home</c>, or null.</summary>
    public static string? ExtractLanguageCode(string url) =>
        Regex.Match(url, "/([a-zA-Z]{2}-[a-zA-Z]{2})/") is { Success: true } match ? match.Groups[1].Value : null;

    /// <summary>Regular expression for a URL pattern in which each <c>{}</c> stands for one path segment.</summary>
    public static string ConvertUrlPatternToRegex(
        string urlPattern, UrlMatch match = UrlMatch.Anywhere, string flexibleSection = FlexibleSection)
    {
        string regex = string.Join("[^/]+", urlPattern.Split(flexibleSection).Select(Regex.Escape));
        return match switch
        {
            UrlMatch.StartsWith => $"^{regex}",
            UrlMatch.EndsWith => $"{regex}$",
            UrlMatch.MatchAll => $"^{regex}$",
            _ => regex,
        };
    }

    [GeneratedRegex("[0-9]+")]
    private static partial Regex DigitsRegex();

    [GeneratedRegex("[0-9]+(\\.[0-9]+)?")]
    private static partial Regex DecimalRegex();

    [GeneratedRegex("\\{trans_key:(.+?)\\}")]
    private static partial Regex TranslationKeyRegex();
}
