using System.Globalization;
using System.Text.RegularExpressions;

namespace TestAutomation.Core.Helpers;

/// <summary>
/// Date helpers. Formats are .NET format strings, which differ from Java's in a few letters
/// (milliseconds are <c>fff</c>, not <c>SSS</c>); names of months and days are always English.
/// </summary>
public static class DateTimeHelper
{
    private const int DefaultMaxDays = 365;

    private static readonly CultureInfo Culture = CultureInfo.InvariantCulture;

    public static string GetTimeStamp(string format = "yyyyMMddHHmmss") => DateTime.Now.ToString(format, Culture);

    /// <summary>True for 12-hour times such as <c>9:05 AM</c>.</summary>
    public static bool ValidateTime(string time) =>
        Regex.IsMatch(time, "^(1[012]|[0-9]):[0-5][0-9]\\s?(AM|PM)$", RegexOptions.IgnoreCase);

    public static int CalculateAge(DateOnly birthDate) => CalculateAge(birthDate, DateOnly.FromDateTime(DateTime.Now));

    public static int CalculateAge(DateOnly birthDate, DateOnly on)
    {
        int age = on.Year - birthDate.Year;
        return birthDate.AddYears(age) > on ? age - 1 : age;
    }

    public static string GetDateTimeFormat(string format, string timeZoneId) =>
        TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, TimeZoneInfo.FindSystemTimeZoneById(timeZoneId)).ToString(format, Culture);

    public static string GetUtcDateTimeWithFormat(string format) => DateTime.UtcNow.ToString(format, Culture);

    public static string GetUtcDateTimeInIso8601() => GetUtcDateTimeWithFormat("yyyy-MM-dd'T'HH:mm:ss.fff'Z'");

    public static DateOnly RandomDateOfBirth()
    {
        var first = new DateOnly(1900, 1, 1);
        var last = new DateOnly(2010, 12, 31);
        return first.AddDays(NumberUtils.GetRandomNumberInRange(0, last.DayNumber - first.DayNumber));
    }

    /// <summary>1 becomes <c>January</c>.</summary>
    public static string ConvertMonthToText(int month) => Culture.DateTimeFormat.GetMonthName(month);

    /// <summary><c>January</c> becomes 1.</summary>
    public static int ConvertMonthToNumber(string month) => DateTime.ParseExact(month, "MMMM", Culture).Month;

    /// <summary>A random date from 1 to <paramref name="maxDays"/> days ago.</summary>
    public static string GetPastDateWithFormat(string format, int maxDays = DefaultMaxDays) =>
        DateTime.Now.AddDays(-NumberUtils.GetRandomNumberInRange(1, maxDays)).ToString(format, Culture);

    /// <summary>A random date 1 to <paramref name="maxDays"/> days from now.</summary>
    public static string GetFutureDateWithFormat(string format, int maxDays = DefaultMaxDays) =>
        DateTime.Now.AddDays(NumberUtils.GetRandomNumberInRange(1, maxDays)).ToString(format, Culture);

    public static string GetNextDateByMonthsWithFormat(string date, int monthsToAdd, string format) =>
        ConvertStringToDate(date, format).AddMonths(monthsToAdd).ToString(format, Culture);

    public static DateOnly ConvertStringToDate(string date, string format) => DateOnly.ParseExact(date, format, Culture);

    public static string ConvertDateFormat(string date, string sourceFormat, string targetFormat) =>
        ConvertStringToDate(date, sourceFormat).ToString(targetFormat, Culture);

    public static string ConvertDateTimeFormat(string dateTime, string sourceFormat, string targetFormat) =>
        DateTime.ParseExact(dateTime, sourceFormat, Culture).ToString(targetFormat, Culture);

    /// <summary>Day, full month name and year.</summary>
    public static string[] GetFormattedDateParts(string date, string format = Constants.UiDateFormat) =>
        ConvertDateFormat(date, format, Constants.UiFullDateFormat).Split(' ');

    public static string GetYear2Chars(string year) => year.Length >= 2 ? year[^2..] : year;
}
