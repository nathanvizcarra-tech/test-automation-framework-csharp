using System.Globalization;
using System.Security.Cryptography;

namespace TestAutomation.Core.Helpers;

public static class NumberUtils
{
    private const double FeetPerMeter = 3.2808;
    private const double PoundsPerKilogram = 2.2046;
    private const double CubicFeetPerLiter = 0.035315;
    private const double PsiPerBar = 14.504;

    public static double StringToDouble(string text) => double.Parse(text, CultureInfo.InvariantCulture);

    public static string DoubleToString(double number) => number.ToString(CultureInfo.InvariantCulture);

    public static int StringToInteger(string text) => int.Parse(text, CultureInfo.InvariantCulture);

    public static double ConvertMetersToFeet(double meters) => meters * FeetPerMeter;

    public static double ConvertFeetToMeters(double feet) => feet / FeetPerMeter;

    public static double ConvertCelsiusToFahrenheit(double celsius) => celsius * 1.8 + 32;

    public static double ConvertFahrenheitToCelsius(double fahrenheit) => (fahrenheit - 32) / 1.8;

    public static double ConvertKilogramsToPounds(double kilograms) => kilograms * PoundsPerKilogram;

    public static double ConvertPoundsToKilograms(double pounds) => pounds / PoundsPerKilogram;

    public static double ConvertLitersToCubicFeet(double liters) => liters * CubicFeetPerLiter;

    public static double ConvertCubicFeetToLiters(double cubicFeet) => cubicFeet / CubicFeetPerLiter;

    public static double ConvertBarToPsi(double bar) => bar * PsiPerBar;

    public static double ConvertPsiToBar(double psi) => psi / PsiPerBar;

    /// <summary>A number below 100000 taken from the clock; unique enough for test data, not random.</summary>
    public static long RandomNum() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() % 100_000;

    /// <summary>A random number from <paramref name="min"/> to <paramref name="max"/>, both included.</summary>
    public static int GetRandomNumberInRange(int min, int max) => RandomNumberGenerator.GetInt32(min, max + 1);

    public static int GetRandomNumberInRangeExcludingNumber(int min, int max, int exclude)
    {
        if (min >= max)
        {
            throw new ArgumentException("Max must be greater than min");
        }
        if (exclude < min || exclude > max)
        {
            throw new ArgumentException("Exclude must be within the range");
        }
        int value = GetRandomNumberInRange(min, max - 1);
        return value >= exclude ? value + 1 : value;
    }
}
