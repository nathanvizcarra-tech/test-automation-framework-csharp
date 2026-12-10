using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;

namespace TestAutomation.Core.Helpers;

/// <summary>
/// Compares PDF files page by page: page size, words and number of pictures. Fonts, colours and the pictures
/// themselves are not compared.
/// </summary>
public static class PdfUtils
{
    /// <summary>A description of the first difference, or null when the documents match.</summary>
    public static string? Compare(string actualPath, string expectedPath)
    {
        using PdfDocument actual = PdfDocument.Open(actualPath);
        using PdfDocument expected = PdfDocument.Open(expectedPath);
        if (actual.NumberOfPages != expected.NumberOfPages)
        {
            return $"Number of pages: actual {actual.NumberOfPages}, expected {expected.NumberOfPages}";
        }
        return Enumerable.Range(1, actual.NumberOfPages)
            .Select(number => ComparePage(number, actual.GetPage(number), expected.GetPage(number)))
            .FirstOrDefault(difference => difference != null);
    }

    public static bool AreEqual(string actualPath, string expectedPath) => Compare(actualPath, expectedPath) == null;

    private static string? ComparePage(int number, Page actual, Page expected)
    {
        if (Math.Abs(actual.Width - expected.Width) > 0.5 || Math.Abs(actual.Height - expected.Height) > 0.5)
        {
            return $"Page {number}: size {actual.Width} x {actual.Height}, expected {expected.Width} x {expected.Height}";
        }
        string[] actualWords = [.. actual.GetWords().Select(word => word.Text)];
        string[] expectedWords = [.. expected.GetWords().Select(word => word.Text)];
        for (int i = 0; i < Math.Max(actualWords.Length, expectedWords.Length); i++)
        {
            string? actualWord = actualWords.ElementAtOrDefault(i);
            string? expectedWord = expectedWords.ElementAtOrDefault(i);
            if (actualWord != expectedWord)
            {
                return $"Page {number}, word {i + 1}: '{actualWord ?? "(end of page)"}', expected '{expectedWord ?? "(end of page)"}'";
            }
        }
        int actualImages = actual.GetImages().Count();
        int expectedImages = expected.GetImages().Count();
        return actualImages == expectedImages ? null : $"Page {number}: {actualImages} pictures, expected {expectedImages}";
    }
}
