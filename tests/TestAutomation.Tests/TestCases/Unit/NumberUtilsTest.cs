using NUnit.Framework;
using TestAutomation.Core.Helpers;

namespace TestAutomation.Tests.TestCases.Unit;

[Category("Unit")]
public sealed class NumberUtilsTest
{
    private const double Delta = 0.01;

    [Test]
    public void UnitConversionsRoundTrip()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(NumberUtils.ConvertMetersToFeet(10), Is.EqualTo(32.808).Within(Delta));
            Assert.That(NumberUtils.ConvertFeetToMeters(NumberUtils.ConvertMetersToFeet(18)), Is.EqualTo(18).Within(Delta));
            Assert.That(NumberUtils.ConvertCelsiusToFahrenheit(100), Is.EqualTo(212).Within(Delta));
            Assert.That(NumberUtils.ConvertFahrenheitToCelsius(32), Is.Zero.Within(Delta));
            Assert.That(NumberUtils.ConvertPoundsToKilograms(NumberUtils.ConvertKilogramsToPounds(5)), Is.EqualTo(5).Within(Delta));
        }
    }

    [Test]
    public void Parsing()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(NumberUtils.StringToInteger("42"), Is.EqualTo(42));
            Assert.That(NumberUtils.StringToDouble("2.5"), Is.EqualTo(2.5));
            Assert.That(NumberUtils.DoubleToString(2.5), Is.EqualTo("2.5"));
        }
    }

    [Test]
    public void RandomNumberInRangeStaysInRange() =>
        Assert.That(Enumerable.Range(0, 50).Select(_ => NumberUtils.GetRandomNumberInRange(3, 7)), Is.All.InRange(3, 7));

    [Test]
    public void RandomNumberExcludingNeverReturnsExcluded() =>
        Assert.That(Enumerable.Range(0, 50).Select(_ => NumberUtils.GetRandomNumberInRangeExcludingNumber(1, 3, 2)),
            Is.All.AnyOf(1, 3));

    [Test]
    public void RandomNumberExcludingRejectsInvalidRange() =>
        Assert.That(() => NumberUtils.GetRandomNumberInRangeExcludingNumber(5, 5, 5), Throws.ArgumentException);
}
