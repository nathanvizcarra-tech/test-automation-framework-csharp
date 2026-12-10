using OpenQA.Selenium;
using SkiaSharp;
using TestAutomation.Core.Common;

namespace TestAutomation.Core.Helpers;

public static class ScreenshotUtils
{
    private static readonly LogHelper Logger = LogHelper.For(typeof(ScreenshotUtils));

    /// <summary>
    /// Saves <c>&lt;testName&gt;_&lt;time&gt;.jpg</c> in the snapshots folder and attaches it to the test report.
    /// Problems are logged, never thrown, so they cannot hide the real test failure.
    /// </summary>
    public static void TakeFailureScreenshot(string testName, WebDriver driver)
    {
        string baseName = $"{FileUtils.RemoveInvalidFileNameChars(testName)}_{DateTimeHelper.GetTimeStamp("HHmmssfff_MMddyy")}";
        string png = Path.Combine(Constants.SnapshotPath, baseName + ".png");
        string jpg = Path.ChangeExtension(png, ".jpg");
        try
        {
            Directory.CreateDirectory(Constants.SnapshotPath);
            File.WriteAllBytes(png, driver.GetScreenshot().AsByteArray);
            ImageUtils.ConvertPngToJpg(png, jpg);
            File.Delete(png);
            Logger.LogFile(jpg, "Screenshot at failure");
        }
        catch (Exception e)
        {
            Logger.Warn("Could not capture a screenshot for {Test:l}: {Error:l}", testName, e.Message);
        }
    }

    /// <summary>Saves the visible part of the page as PNG and returns the path.</summary>
    public static string TakeScreenshotNoScroll(WebDriver driver, string folder, string? name = null)
    {
        using SKBitmap image = Capture(driver);
        return Save(driver, image, folder, name);
    }

    /// <summary>Scrolls through the page, joins the pictures into one PNG and returns the path.</summary>
    public static string TakeScreenshotFullPage(WebDriver driver, string folder, string? name = null)
    {
        ScrollTo(driver, 0);
        using SKBitmap first = Capture(driver);
        double ratio = DevicePixelRatio(driver);
        int viewHeight = (int)(first.Height / ratio);
        int pageHeight = (int)LargestOf(driver, "Height");
        if (pageHeight - viewHeight <= 40)
        {
            return Save(driver, first, folder, name);
        }

        using var page = new SKBitmap(first.Width, (int)(pageHeight * ratio));
        using (var canvas = new SKCanvas(page))
        {
            canvas.DrawBitmap(first, 0, 0, SKSamplingOptions.Default);
            for (int top = viewHeight; top < pageHeight; top += viewHeight)
            {
                // The last part cannot scroll a whole screen: draw it where the browser really stops
                int visibleTop = Math.Min(top, pageHeight - viewHeight);
                ScrollTo(driver, visibleTop);
                using SKBitmap part = Capture(driver);
                canvas.DrawBitmap(part, 0, (float)(visibleTop * ratio), SKSamplingOptions.Default);
            }
        }
        ScrollTo(driver, 0);
        return Save(driver, page, folder, name);
    }

    private static SKBitmap Capture(WebDriver driver) => ImageUtils.Load(driver.GetScreenshot().AsByteArray);

    private static string Save(WebDriver driver, SKBitmap image, string folder, string? name)
    {
        string path = Path.Combine(folder, name == null ? FileUtils.GenerateFileName(".png") : name + ".png");
        // High-density screens give larger pictures; bring them back to the size of the page
        double scale = DevicePixelRatio(driver) > 1 ? image.Width / LargestOf(driver, "Width") : 1;
        if (scale > 1)
        {
            using SKBitmap resized = ImageUtils.Resize(image, (int)(image.Width / scale), (int)(image.Height / scale));
            ImageUtils.SavePng(resized, path);
        }
        else
        {
            ImageUtils.SavePng(image, path);
        }
        return path;
    }

    private static void ScrollTo(WebDriver driver, int top)
    {
        driver.ExecuteScript("window.scrollTo(0, arguments[0]);", top);
        CommonActions.HoldOnMs(200);
        for (int i = 0; i < 5 && Math.Abs(Number(driver, "return window.pageYOffset;") - top) >= 3; i++)
        {
            CommonActions.HoldOnMs(50);
        }
    }

    private static double DevicePixelRatio(WebDriver driver) => Number(driver, "return window.devicePixelRatio || 1;");

    private static double LargestOf(WebDriver driver, string side) => Number(driver,
        $"const b = document.body, e = document.documentElement; return Math.max(b.scroll{side}, e.scroll{side}, "
        + $"b.offset{side}, e.offset{side}, b.client{side}, e.client{side});");

    private static double Number(WebDriver driver, string script) => Convert.ToDouble(driver.ExecuteScript(script));
}
