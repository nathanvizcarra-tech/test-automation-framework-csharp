using System.Text.Json.Nodes;
using NUnit.Framework;
using SkiaSharp;
using TestAutomation.Core.Helpers;

namespace TestAutomation.Tests.TestCases.Unit;

[Category("Unit")]
public sealed class HelpersTest
{
    private readonly string _folder = Directory.CreateTempSubdirectory("automation-").FullName;

    [TearDown]
    public void DeleteFolder() => FileUtils.DeleteDirectory(_folder);

    // Test vectors of RFC 6238, shortened to six digits
    [TestCase(59, "287082")]
    [TestCase(1111111109, "081804")]
    [TestCase(1234567890, "005924")]
    public void TotpMatchesRfc6238(long seconds, string expected) =>
        Assert.That(OtpHelper.GenerateTotp("GEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJQ", DateTimeOffset.FromUnixTimeSeconds(seconds)),
            Is.EqualTo(expected));

    [Test]
    public void DatesAreConverted()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(DateTimeHelper.ConvertDateFormat("05 Jan 2024", "dd MMM yyyy", "yyyy-MM-dd"), Is.EqualTo("2024-01-05"));
            Assert.That(DateTimeHelper.ConvertMonthToNumber("January"), Is.EqualTo(1));
            Assert.That(DateTimeHelper.CalculateAge(new DateOnly(2000, 6, 15), new DateOnly(2024, 6, 14)), Is.EqualTo(23));
            Assert.That(DateTimeHelper.CalculateAge(new DateOnly(2000, 6, 15), new DateOnly(2024, 6, 15)), Is.EqualTo(24));
        }
    }

    [Test]
    public void JsonCompareIgnoresArrayOrderAndReportsDifferences()
    {
        JsonNode expected = JsonNode.Parse("""{"a":[1,2],"b":{"c":"x"}}""")!;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(JsonHelper.Compare(JsonNode.Parse("""{"b":{"c":"x"},"a":[2,1]}"""), expected), Is.Empty);
            Assert.That(JsonHelper.Compare(JsonNode.Parse("""{"a":[1,2],"b":{"c":"y"}}"""), expected),
                Is.EqualTo(new[] { "$.b.c: actual \"y\", expected \"x\"" }));
        }
    }

    [Test]
    public void ExcelRowsAreReadAsText()
    {
        using var excel = new ExcelHelper("testdatanew/sample/api/SAMPLE_API_Data.xlsx");
        List<Dictionary<string, string>> rows = excel.GetRows("API_STATUS_001");
        Assert.That(rows, Has.Count.EqualTo(2));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(rows[0]["path"], Is.EqualTo("/posts"));
            Assert.That(rows[0]["EXPECTEDSTATUS"], Is.EqualTo("200"), "Column names are not case-sensitive");
            Assert.That(rows[1]["expectedStatus"], Is.EqualTo("404"));
        }
    }

    [Test]
    public void ImagesAreCompared()
    {
        string white = SaveImage("white", SKColors.White);
        string black = SaveImage("black", SKColors.Black);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(ImageUtils.CompareTwoImages(white, white), Is.True);
            Assert.That(ImageUtils.CompareTwoImages(white, black), Is.False);
            Assert.That(ImageUtils.CompareTwoImages(white, white), Is.True, "An earlier difference has no effect");
        }
    }

    [Test]
    public void PdfsAreCreatedAndCompared()
    {
        SaveImage("page", SKColors.Blue);
        string first = Path.Combine(_folder, "first.pdf");
        string second = Path.Combine(_folder, "second.pdf");
        ImagePdf.Create(first, 50, ("Baseline", _folder));
        ImagePdf.Create(second, 50, ("French", _folder));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(PdfUtils.Compare(first, first), Is.Null);
            Assert.That(PdfUtils.Compare(second, first), Is.EqualTo("Page 1, word 1: 'French', expected 'Baseline'"));
        }
    }

    private string SaveImage(string name, SKColor color)
    {
        using var image = new SKBitmap(40, 30);
        image.Erase(color);
        string path = Path.Combine(_folder, name + ".png");
        ImageUtils.SavePng(image, path);
        return path;
    }
}
