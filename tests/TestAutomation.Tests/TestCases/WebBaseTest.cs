using TestAutomation.Core.Helpers;
using TestAutomation.Core.Testing;

namespace TestAutomation.Tests.TestCases;

/// <summary>Put helpers shared by all of your web tests here: signing in, common navigation, data per environment.</summary>
public abstract class WebBaseTest : BaseTest
{
    /// <summary>Profile key of the application's base URL.</summary>
    protected const string BaseUrl = Constants.BaseUrl;

    /// <summary>
    /// The column <c>&lt;key&gt;Production</c> or <c>&lt;key&gt;Staging</c> of a data row, depending on the active
    /// profile, or else the column <c>&lt;key&gt;</c>.
    /// </summary>
    protected string GetDataValueByEnvironment(IReadOnlyDictionary<string, string> data, string key) =>
        data.GetValueOrDefault(key + (IsProductionEnv ? "Production" : "Staging"))
        ?? data.GetValueOrDefault(key)
        ?? throw new KeyNotFoundException($"The data row has no column '{key}'");
}
