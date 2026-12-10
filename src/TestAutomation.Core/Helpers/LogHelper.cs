using System.Diagnostics.CodeAnalysis;
using NUnit.Framework;
using Serilog;
using Serilog.Core;
using Serilog.Events;
using Serilog.Formatting.Display;

namespace TestAutomation.Core.Helpers;

/// <summary>
/// Logging used across the framework. Lines go to the output of the running test (so they end up in the test
/// report) and to <c>test-output/automation.log</c>. Create one per class with <see cref="For{T}"/>.
/// </summary>
public sealed class LogHelper
{
    private const string Template =
        "{Timestamp:HH:mm:ss.fff} {Level:u4} [{ThreadId}] {SourceContext} - {Message:lj}{NewLine}{Exception}";

    private static readonly Lazy<Logger> Root = new(CreateRoot);

    private readonly Lazy<ILogger> _logger;

    private LogHelper(Type type) => _logger = new Lazy<ILogger>(() => Root.Value.ForContext("SourceContext", type.Name));

    public static LogHelper For<T>() => For(typeof(T));

    public static LogHelper For(Type type) => new(type);

    public void Debug(string template, params object?[] args) => _logger.Value.Debug(template, args);

    public void Info(string template, params object?[] args) => _logger.Value.Information(template, args);

    public void Warn(string template, params object?[] args) => _logger.Value.Warning(template, args);

    public void Error(string template, params object?[] args) => _logger.Value.Error(template, args);

    public void Error(Exception exception, string template, params object?[] args) =>
        _logger.Value.Error(exception, template, args);

    /// <summary>Logs the message as an error and fails the test.</summary>
    [DoesNotReturn]
    public void Fail(string message)
    {
        _logger.Value.Error("{Reason:l}", message);
        // Thrown rather than Assert.Fail, which would carry on inside an Assert.Multiple block
        throw new AssertionException(message);
    }

    /// <summary>Attaches a file, such as a screenshot, to the running test's report.</summary>
    public void LogFile(string path, string description)
    {
        Info("{Description:l}: {Path:l}", description, path);
        TestContext.AddTestAttachment(path, description);
    }

    private static Logger CreateRoot()
    {
        LogEventLevel level = Enum.TryParse(ParameterHelper.Get(Constants.LogLevel), ignoreCase: true, out LogEventLevel parsed)
            ? parsed
            : LogEventLevel.Information;
        return new LoggerConfiguration()
            .MinimumLevel.Is(level)
            .Enrich.With(new ThreadIdEnricher())
            .WriteTo.Sink(new TestOutputSink())
            .WriteTo.File(Constants.LogFilePath, outputTemplate: Template, shared: true,
                rollingInterval: RollingInterval.Day, retainedFileCountLimit: 7)
            .CreateLogger();
    }

    private sealed class TestOutputSink : ILogEventSink
    {
        private readonly MessageTemplateTextFormatter _formatter = new(Template);

        public void Emit(LogEvent logEvent)
        {
            using var line = new StringWriter();
            _formatter.Format(logEvent, line);
            TestContext.Out.Write(line.ToString());
        }
    }

    private sealed class ThreadIdEnricher : ILogEventEnricher
    {
        public void Enrich(LogEvent logEvent, ILogEventPropertyFactory factory) =>
            logEvent.AddPropertyIfAbsent(factory.CreateProperty("ThreadId", Environment.CurrentManagedThreadId));
    }
}
