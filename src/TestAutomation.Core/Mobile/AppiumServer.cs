using System.Text.Json.Nodes;
using OpenQA.Selenium.Appium.Service;
using OpenQA.Selenium.Appium.Service.Options;
using TestAutomation.Core.Helpers;

namespace TestAutomation.Core.Mobile;

/// <summary>Starts and stops the local Appium server, and knows which server the run uses.</summary>
public static class AppiumServer
{
    private static readonly Lock Gate = new();
    private static AppiumLocalService? _service;

    /// <summary>Starts Appium on this machine unless it already runs or the device cloud is used.</summary>
    public static void StartLocalService()
    {
        lock (Gate)
        {
            if (RunContext.IsKobiton || _service is { IsRunning: true })
            {
                return;
            }
            OptionCollector arguments = new OptionCollector()
                .AddArguments(GeneralOptionList.OverrideSession())
                .AddArguments(GeneralOptionList.LogLevel("error"))
                .AddArguments(KeyValuePair.Create("--allow-insecure", "chromedriver_autodownload"));
            _service = new AppiumServiceBuilder()
                .WithIPAddress(Constants.DefaultAppiumServer)
                .UsingPort(Constants.DefaultAppiumPort)
                .WithArguments(arguments)
                .WithLogFile(new FileInfo(Path.Combine(Constants.RunDirectory, "appium.log")))
                .Build();
            _service.Start();
        }
    }

    public static void StopLocalService()
    {
        lock (Gate)
        {
            _service?.Dispose();
            _service = null;
        }
    }

    /// <summary>URL of the server; for the device cloud it holds credentials, so do not log it.</summary>
    public static Uri GetServerUrl()
    {
        if (!RunContext.IsKobiton)
        {
            return new Uri($"http://{Constants.DefaultAppiumServer}:{Constants.DefaultAppiumPort}/");
        }
        JsonObject credential = JsonHelper.ReadObject(Constants.KobitonCredentialPath);
        return new Uri(credential["serverUrl"]!.GetValue<string>());
    }
}
