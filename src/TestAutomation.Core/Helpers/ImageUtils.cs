using System.Globalization;
using SkiaSharp;

namespace TestAutomation.Core.Helpers;

public static class ImageUtils
{
    private const double MaxDifferencePercent = 0.1;

    private static readonly LogHelper Logger = LogHelper.For(typeof(ImageUtils));

    public static SKBitmap Load(string path) => Load(File.ReadAllBytes(path));

    public static SKBitmap Load(byte[] bytes) =>
        SKBitmap.Decode(bytes) ?? throw new InvalidDataException("Not a readable image");

    public static void SavePng(SKBitmap image, string path) => Save(image, path, SKEncodedImageFormat.Png, 100);

    /// <summary>Saves the picture of a <c>data:image/...;base64,...</c> URL as PNG.</summary>
    public static void SaveImageFromBase64(string dataUrl, string path)
    {
        using SKBitmap image = Load(Convert.FromBase64String(dataUrl.Split("base64,")[1]));
        SavePng(image, path);
    }

    /// <summary>
    /// True when two images differ by less than 0.1 %. Also writes a copy of the second image with every changed
    /// pixel in red to <paramref name="resultDir"/> (by default the folder of the second image).
    /// </summary>
    public static bool CompareTwoImages(string baseImagePath, string changedImagePath, string? resultDir = null)
    {
        using SKBitmap baseline = Load(baseImagePath);
        using SKBitmap original = Load(changedImagePath);
        bool sameSize = original.Width == baseline.Width && original.Height == baseline.Height;
        if (!sameSize)
        {
            Logger.Warn("Resizing the {Width} x {Height} image to the baseline's {BaseWidth} x {BaseHeight}",
                original.Width, original.Height, baseline.Width, baseline.Height);
        }
        using SKBitmap changed = sameSize ? original.Copy() : Resize(original, baseline.Width, baseline.Height);

        SKColor[] before = baseline.Pixels;
        SKColor[] after = changed.Pixels;
        long difference = 0;
        for (int i = 0; i < before.Length; i++)
        {
            if (before[i] != after[i])
            {
                difference += Math.Abs(before[i].Red - after[i].Red)
                              + Math.Abs(before[i].Green - after[i].Green)
                              + Math.Abs(before[i].Blue - after[i].Blue);
                after[i] = SKColors.Red;
            }
        }
        double percentage = difference / (before.Length * 3.0 * 255) * 100;
        Logger.Info("Image difference: {Percentage:F4} %", percentage);

        using var result = new SKBitmap(new SKImageInfo(baseline.Width, baseline.Height, SKColorType.Rgba8888, SKAlphaType.Unpremul));
        result.Pixels = after;
        string suffix = percentage.ToString("F4", CultureInfo.InvariantCulture).Replace('.', '_');
        SavePng(result, Path.Combine(
            resultDir ?? Path.GetDirectoryName(Path.GetFullPath(changedImagePath))!,
            $"{Path.GetFileNameWithoutExtension(changedImagePath)}_Result_{suffix}.png"));
        return percentage < MaxDifferencePercent;
    }

    public static void ConvertPngToJpg(string input, string output, int quality = 75)
    {
        using SKBitmap image = Load(input);
        using var flat = new SKBitmap(new SKImageInfo(image.Width, image.Height, SKColorType.Rgba8888, SKAlphaType.Opaque));
        using (var canvas = new SKCanvas(flat))
        {
            canvas.Clear(SKColors.White); // JPG has no transparency
            canvas.DrawBitmap(image, 0, 0, SKSamplingOptions.Default);
        }
        Save(flat, output, SKEncodedImageFormat.Jpeg, quality);
    }

    public static void CompressJpgFile(string input, string output)
    {
        using SKBitmap image = Load(input);
        Save(image, output, SKEncodedImageFormat.Jpeg, 50);
    }

    public static SKBitmap Resize(SKBitmap image, int width, int height) =>
        image.Resize(new SKImageInfo(width, height), new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear))
        ?? throw new InvalidOperationException($"Cannot resize the image to {width} x {height}");

    private static void Save(SKBitmap image, string path, SKEncodedImageFormat format, int quality)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        using FileStream file = File.Create(path);
        if (!image.Encode(file, format, quality))
        {
            throw new IOException($"Cannot write {path} as {format}");
        }
    }
}
