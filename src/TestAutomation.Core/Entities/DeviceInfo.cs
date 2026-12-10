namespace TestAutomation.Core.Entities;

/// <summary>A device offered by the device cloud.</summary>
public sealed record DeviceInfo(
    string DeviceName,
    string PlatformName,
    string PlatformVersion,
    string BrowserName,
    string Udid,
    bool IsCloud,
    bool IsMyOrg);
