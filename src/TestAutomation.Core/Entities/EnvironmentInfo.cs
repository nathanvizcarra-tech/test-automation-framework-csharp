namespace TestAutomation.Core.Entities;

/// <summary>Where and how to sign in to an API under test.</summary>
public sealed record EnvironmentInfo
{
    public required string AuthUrl { get; init; }
    public required string Username { get; init; }
    public required string Password { get; init; }
    public string ClientId { get; init; } = "";
    public string BaseUrl { get; init; } = "";

    /// <summary>Keeps the password out of logs and assertion messages.</summary>
    public override string ToString() => $"{Username} at {AuthUrl}";
}
