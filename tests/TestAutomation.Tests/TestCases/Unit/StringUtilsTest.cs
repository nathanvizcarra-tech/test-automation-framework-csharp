using NUnit.Framework;
using TestAutomation.Core.Helpers;

namespace TestAutomation.Tests.TestCases.Unit;

[Category("Unit")]
public sealed class StringUtilsTest
{
    [Test]
    public void GenerateEmailAliasAddressAddsSuffix() =>
        Assert.That(StringUtils.GenerateEmailAliasAddress("qa.user@example.com", "run42"), Is.EqualTo("qa.user+run42@example.com"));

    [Test]
    public void RandomEmailConcatenatesParts() =>
        Assert.That(StringUtils.RandomEmail("qa.user", "@example.com", 123), Is.EqualTo("qa.user123@example.com"));

    [Test]
    public void UpdateUrlBaseEnvReplacesEnvironment() =>
        Assert.That(StringUtils.UpdateUrlBaseEnv("https://staging.example.com/app", "staging", "www"),
            Is.EqualTo("https://www.example.com/app"));

    [Test]
    public void ConvertToListSplitsOnDelimiterAndTrimsSingleSpaces()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(StringUtils.ConvertToList("a, b,c", ","), Is.EqualTo(new[] { "a", "b", "c" }));
            Assert.That(StringUtils.ConvertToList("line1\nline2"), Is.EqualTo(new[] { "line1", "line2" }));
            Assert.That(StringUtils.ConvertToList("", ","), Is.Empty);
        }
    }

    [Test]
    public void GenerateCombinationsReturnsAllNonEmptySubsets()
    {
        List<List<string>> combinations = StringUtils.GenerateCombinations(["A", "B", "C"]);
        Assert.That(combinations, Has.Count.EqualTo(7));
        Assert.That(combinations, Does.Contain(new List<string> { "A", "B", "C" }));
    }

    [Test]
    public void NumberConversions()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(StringUtils.ConvertStringTo2DigitNumber("3.14159"), Is.EqualTo("3.14"));
            Assert.That(StringUtils.ConvertStringToInteger("Total: 42 items"), Is.EqualTo(42));
            Assert.That(StringUtils.RemoveNonNumberCharsFromString("$1,234.50"), Is.EqualTo("123450"));
            Assert.That(StringUtils.RemoveNonNumberCharsExceptDot("$1,234.50"), Is.EqualTo("1234.50"));
        }
    }

    [Test]
    public void ConvertStringToIntegerFailsWithoutDigits() =>
        Assert.That(() => StringUtils.ConvertStringToInteger("no digits"), Throws.ArgumentException);

    [TestCase("plain", "'plain'")]
    [TestCase("it's", "\"it's\"")]
    [TestCase("it's \"quoted\"", "concat('it',\"'\",'s \"quoted\"')")]
    public void XpathExpressionQuotesSafely(string value, string expected) =>
        Assert.That(StringUtils.XpathExpression(value), Is.EqualTo(expected));

    [Test]
    public void SubstringHelpers()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(StringUtils.SubstringBetween("id=[123]", "[", "]"), Is.EqualTo("123"));
            Assert.That(StringUtils.SubstringBetween("no brackets", "[", "]"), Is.Null);
            Assert.That(StringUtils.ExtractSubstringAfter("Order:", "Order: 98765"), Is.EqualTo("98765"));
            Assert.That(StringUtils.ExtractSubstringAfter("Missing:", "Order: 98765"), Is.Empty);
            Assert.That(StringUtils.RemoveSpecialCharacters("a-b_c d!1"), Is.EqualTo("abcd1"));
        }
    }

    [Test]
    public void RandomStringsHaveRequestedLength()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(StringUtils.RandomString(12), Has.Length.EqualTo(12));
            Assert.That(StringUtils.RandomNumeric(8), Does.Match("^[0-9]{8}$"));
            Assert.That(StringUtils.RandomAlphabetic(6), Does.Match("^[A-Za-z]{6}$"));
            Assert.That(StringUtils.GenerateRandomPassword(12), Has.Length.EqualTo(12));
        }
    }

    [Test]
    public void ProcessParameterReplacesTranslationKeys()
    {
        var strings = new Dictionary<string, string> { ["greeting"] = "Hello" };
        Assert.That(StringUtils.ProcessParameter("{trans_key:greeting} world", strings), Is.EqualTo("Hello world"));
    }

    [Test]
    public void UrlPatternStandsForOnePathSegment()
    {
        string regex = StringUtils.ConvertUrlPatternToRegex("/users/{}/edit", UrlMatch.EndsWith);
        using (Assert.EnterMultipleScope())
        {
            Assert.That("https://example.com/users/42/edit", Does.Match(regex));
            Assert.That("https://example.com/users/42/7/edit", Does.Not.Match(regex));
        }
    }
}
