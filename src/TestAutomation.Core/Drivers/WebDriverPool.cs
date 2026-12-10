using System.Collections.Concurrent;
using OpenQA.Selenium;
using OpenQA.Selenium.Support.Events;
using TestAutomation.Core.Helpers;

namespace TestAutomation.Core.Drivers;

/// <summary>
/// Keeps one browser session per browser name <em>per thread</em>, so tests can run in parallel without sharing a
/// driver. Every session that is still open is closed by <see cref="QuitAll"/> at the end of the run.
/// <para>Tests must be synchronous: an <c>async</c> test may resume on another thread and get another session.</para>
/// </summary>
public sealed class WebDriverPool
{
    private static readonly LogHelper Logger = LogHelper.For<WebDriverPool>();

    private readonly ThreadLocal<Dictionary<string, Session>> _sessionsOfThread = new(() => []);
    private readonly ConcurrentDictionary<Session, byte> _openSessions = new();
    private readonly ConcurrentQueue<IWebDriverListener> _listeners = new();

    private WebDriverPool()
    {
    }

    public static WebDriverPool Instance { get; } = new();

    /// <summary>Adds a listener to every session started from now on.</summary>
    public void AddListener(IWebDriverListener listener) => _listeners.Enqueue(listener);

    /// <summary>The calling thread's session for this browser, started when there is none open.</summary>
    public Session GetSession(string browserName, string? seleniumServer)
    {
        Dictionary<string, Session> mine = _sessionsOfThread.Value!;
        if (mine.TryGetValue(browserName, out Session? existing))
        {
            if (existing.IsOpen)
            {
                return existing;
            }
            _openSessions.TryRemove(existing, out _);
        }
        Logger.Info("Starting '{Browser:l}' ({Where:l})", browserName,
            DriverLauncher.IsLocal(seleniumServer) ? "local" : $"grid {seleniumServer}");
        WebDriver raw = DriverLauncher.Launch(BrowserOptions.ForBrowser(browserName), seleniumServer);
        var created = new Session(raw, Decorate(raw));
        mine[browserName] = created;
        _openSessions[created] = 0;
        return created;
    }

    /// <summary>Closes every session started by any thread.</summary>
    public void QuitAll()
    {
        foreach (Session session in _openSessions.Keys)
        {
            if (!_openSessions.TryRemove(session, out _))
            {
                continue;
            }
            try
            {
                session.Raw.Quit();
            }
            catch (WebDriverException e)
            {
                Logger.Warn("Ignoring error while closing a browser: {Error:l}", e.Message);
            }
        }
    }

    private IWebDriver Decorate(WebDriver raw)
    {
        if (_listeners.IsEmpty)
        {
            return raw;
        }
        var decorated = new EventFiringWebDriver(raw);
        foreach (IWebDriverListener listener in _listeners)
        {
            listener.Attach(decorated);
        }
        return decorated;
    }

    /// <summary>A started browser.</summary>
    /// <param name="Raw">The driver itself, for screenshots, capabilities and scripts.</param>
    /// <param name="Decorated">The same driver, reporting navigation and clicks to the registered listeners.</param>
    public sealed record Session(WebDriver Raw, IWebDriver Decorated)
    {
        public bool IsOpen => Raw.SessionId != null;
    }
}
