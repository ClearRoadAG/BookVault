using Microsoft.Extensions.Logging;
using System.IO;

namespace BookVault.Desktop;

// Accept only fixed event codes. Never format exception, scope or message payloads.
internal sealed class EventLogProvider(string folder, string? category = null) : ILoggerProvider, ILogger
{
    public ILogger CreateLogger(string categoryName) => new EventLogProvider(folder, categoryName);
    public bool IsEnabled(LogLevel level) => level >= LogLevel.Information;
    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
    public void Dispose() { }

    public void Log<TState>(LogLevel level, EventId id, TState state,
        Exception? exception, Func<TState, Exception?, string> formatter)
    {
        if ((category == typeof(App).FullName && id.Id is 1 or 5 && level == LogLevel.Information) ||
            (category == typeof(ShellViewModel).FullName && (id.Id, level) is
                (2, LogLevel.Warning) or (7, LogLevel.Information) or (8 or 10 or 12, LogLevel.Error) or (9 or 11, LogLevel.Information)))
            Write(folder, id.Id);
    }

    private static readonly object Gate = new();
    internal static void Write(string directory, int code)
    {
        if (!Path.IsPathFullyQualified(directory)) return;
        var severity = code switch { 1 or 5 or 7 or 9 or 11 => LogLevel.Information, 2 or 4 => LogLevel.Warning, _ => LogLevel.Error };
        try
        {
            lock (Gate)
            {
                Directory.CreateDirectory(directory);
                var path = Path.Combine(directory, "events.log");
                if (File.Exists(path) && new FileInfo(path).Length > 256_000)
                    File.Move(path, path + ".bak", true);
                File.AppendAllText(path, $"{DateTimeOffset.UtcNow:O} level={severity} event={code}{Environment.NewLine}");
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
    }
}
