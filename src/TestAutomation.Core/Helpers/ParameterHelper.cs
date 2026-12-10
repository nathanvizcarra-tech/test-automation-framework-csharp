using Microsoft.Extensions.Configuration;
using NUnit.Framework;

namespace TestAutomation.Core.Helpers;

/// <summary>
/// Run settings and profile values. Later sources win:
/// <list type="number">
///   <item><c>appsettings.json</c>: run-wide defaults;</item>
///   <item><c>appsettings.{profile}.json</c>: the environment under test;</item>
///   <item>environment variables starting with <c>AUTOMATION_</c>, e.g. <c>AUTOMATION_browserName</c>;</item>
///   <item>test run parameters: the suite's <c>.runsettings</c> file and the command line.</item>
/// </list>
/// </summary>
public static class ParameterHelper
{
    public const string EnvironmentPrefix = "AUTOMATION_";

    private static readonly Lock Gate = new();
    private static volatile IConfigurationRoot? _configuration;
    private static volatile string _profile = "";

    /// <summary>Name of the active profile, or an empty string when none is set.</summary>
    public static string Profile
    {
        get
        {
            _ = Configuration;
            return _profile;
        }
    }

    private static IConfigurationRoot Configuration
    {
        get
        {
            if (_configuration is { } ready)
            {
                return ready;
            }
            lock (Gate)
            {
                return _configuration ??= Load(profile: null);
            }
        }
    }

    /// <summary>The value of <paramref name="key"/>, or null when it is missing or empty.</summary>
    public static string? Get(string key) => Configuration[key] is { Length: > 0 } value ? value : null;

    public static string Get(string key, string fallback) => Get(key) ?? fallback;

    /// <summary>The value of <paramref name="key"/>; throws a clear error when the active profile does not set it.</summary>
    public static string GetRequired(string key) =>
        Get(key) ?? throw new KeyNotFoundException($"'{key}' is not set. Active profile: '{Profile}'");

    public static bool GetBool(string key) => bool.TryParse(Get(key), out bool value) && value;

    public static int GetInt(string key, int fallback) => int.TryParse(Get(key), out int value) ? value : fallback;

    /// <summary>Switches the whole run to another profile. Not for use while tests run in parallel.</summary>
    public static void UseProfile(string profile)
    {
        lock (Gate)
        {
            _configuration = Load(profile);
        }
    }

    private static IConfigurationRoot Load(string? profile)
    {
        string name = (profile ?? Build("")[Constants.ExecutionProfile] ?? "").Trim().ToLowerInvariant();
        IConfigurationRoot configuration = Build(name);
        _profile = name;
        return configuration;
    }

    private static IConfigurationRoot Build(string profile)
    {
        IConfigurationBuilder builder = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: true);
        if (profile.Length > 0)
        {
            builder.AddJsonFile($"appsettings.{profile}.json", optional: false);
        }
        var runParameters = TestContext.Parameters.Names
            .Select(key => KeyValuePair.Create(key, TestContext.Parameters[key]));
        return builder.AddEnvironmentVariables(EnvironmentPrefix).AddInMemoryCollection(runParameters).Build();
    }
}
