namespace TestAutomation.Core.Helpers;

/// <summary>Run-wide state chosen when a mobile or screenshot-comparison run starts.</summary>
public static class RunContext
{
    public static string RunMode { get; set; } = "Local";
    public static string RunType { get; set; } = Mobile.MobileDriverPool.SafariIos;
    public static string StartApp { get; set; } = Constants.MainApp;
    public static string AppLanguage { get; set; } = Constants.DefaultLanguage;
    public static string ComparisonLanguage { get; set; } = Constants.BaselineComparisonLanguage;

    public static bool IsKobiton => RunMode.Equals(Constants.Kobiton, StringComparison.OrdinalIgnoreCase);
    public static bool IsBaselineLanguage => ComparisonLanguage == Constants.BaselineComparisonLanguage;
}
