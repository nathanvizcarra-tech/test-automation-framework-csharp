using System.Text.RegularExpressions;
using TestAutomation.Core.Aws;
using TestAutomation.Core.Common;

namespace TestAutomation.Core.Helpers;

public static class FileUtils
{
    private static readonly LogHelper Logger = LogHelper.For(typeof(FileUtils));

    /// <summary>Absolute path of a file below the <c>Resources</c> folder.</summary>
    public static string GetResourcePath(string relativePath) =>
        Path.GetFullPath(Path.Combine(Constants.ResourcesDir, relativePath));

    public static string GenerateFileName(string extension) => DateTimeHelper.GetTimeStamp("yyyyMMddHHmmssfff") + extension;

    public static string RemoveInvalidFileNameChars(string input) => Regex.Replace(input, "[\\\\/:*?\"<>|]", "");

    public static List<string> GetAllFilesInDirectory(string folder) =>
        Directory.Exists(folder) ? [.. Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories)] : [];

    /// <summary>Writes text, trying again for a while when another process holds the file.</summary>
    public static void WriteText(string path, string text, bool append = false)
    {
        for (int attempt = 1; ; attempt++)
        {
            try
            {
                if (append)
                {
                    File.AppendAllText(path, text);
                }
                else
                {
                    File.WriteAllText(path, text);
                }
                return;
            }
            catch (IOException e) when (attempt < Constants.MaxRetryCount)
            {
                Logger.Warn("Cannot write {Path:l} yet: {Error:l}", path, e.Message);
                CommonActions.HoldOn(Constants.Timeout1S);
            }
        }
    }

    /// <summary>Deletes the folder and everything in it.</summary>
    public static void DeleteDirectory(string folder)
    {
        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    /// <summary>Deletes the files directly inside the folder, skipping those in use.</summary>
    public static void DeleteFilesInFolder(string folder)
    {
        if (!Directory.Exists(folder))
        {
            return;
        }
        foreach (string file in Directory.GetFiles(folder))
        {
            try
            {
                File.Delete(file);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                Logger.Info("Failed to delete {File:l}: {Error:l}", file, e.Message);
            }
        }
    }

    public static void RenameFileInFolder(string folder, string oldName, string newName) =>
        File.Move(Path.Combine(folder, oldName), Path.Combine(folder, newName));

    /// <summary>Moves a file into a folder, replacing a file of the same name.</summary>
    public static void MoveFile(string sourceFile, string destinationFolder)
    {
        Directory.CreateDirectory(destinationFolder);
        File.Move(sourceFile, Path.Combine(destinationFolder, Path.GetFileName(sourceFile)), overwrite: true);
    }

    public static void MoveFiles(string sourceFolder, string destinationFolder)
    {
        foreach (string file in Directory.GetFiles(sourceFolder))
        {
            MoveFile(file, destinationFolder);
        }
    }

    /// <summary>PDF of the baseline and translated screenshots; does nothing while the baseline itself is recorded.</summary>
    public static void CreateComparisonPdf(string fileName, int scalePercent = 16)
    {
        if (!RunContext.IsBaselineLanguage)
        {
            string language = Path.GetFileNameWithoutExtension(fileName).Split('_')[0];
            ImagePdf.Create(fileName, scalePercent, ("Baseline", Constants.BaselineDir), (language, Constants.CompareDir));
        }
    }

    /// <summary>Uploads a comparison PDF to S3; does nothing while the baseline itself is recorded.</summary>
    public static void UploadComparisonPdf(string s3Folder, string path)
    {
        if (!RunContext.IsBaselineLanguage)
        {
            using var s3 = new S3Service();
            s3.UploadFile(s3Folder, path);
        }
    }
}
