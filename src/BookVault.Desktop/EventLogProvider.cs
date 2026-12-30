using Microsoft.Extensions.Logging;
using System.IO;

namespace BookVault.Desktop;

// Accept only fixed event codes. Never format exception, scope or message payloads.
internal sealed class EventLogProvider(string folder) : ILoggerProvider, ILogger
{
    public ILogger CreateLogger(string categoryName) => this;
    public bool IsEnabled(LogLevel level) => level >= LogLevel.Information;
    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
    public void Dispose() { }

    public void Log<TState>(LogLevel level, EventId id, TState state,
        Exception? exception, Func<TState, Exception?, string> formatter)
    {
        if (id.Id is >= 1 and <= 6) Write(folder, id.Id);
    }

    private static readonly object Gate = new();
    internal static void Write(string directory, int code)
    {
        try
        {
            lock (Gate)
            {
                Directory.CreateDirectory(directory);
                var path = Path.Combine(directory, "events.log");
                if (File.Exists(path) && new FileInfo(path).Length > 256_000)
                    File.Move(path, path + ".bak", true);
                File.AppendAllText(path, $"{DateTimeOffset.UtcNow:O} event={code}{Environment.NewLine}");
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
    }
}
