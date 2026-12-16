using System.Collections.Concurrent;

namespace Lockte.Web.Monitoring;

public sealed record LoggedError(DateTimeOffset At, LogLevel Level, string Category, string Message, string? Exception);

/// <summary>
/// The last <see cref="Capacity"/> errors and warnings the app logged, kept in memory for /admin/monitor (gone at restart — the
/// container log keeps everything: <c>docker compose logs app</c>).
/// </summary>
public sealed class RecentErrors
{
    public const int Capacity = 100;
    private readonly ConcurrentQueue<LoggedError> entries = new();

    public DateTimeOffset Since { get; } = DateTimeOffset.UtcNow;
    public int TotalErrors => totalErrors;
    public int TotalWarnings => totalWarnings;
    private int totalErrors, totalWarnings;

    public void Add(LoggedError error)
    {
        if (error.Level >= LogLevel.Error) Interlocked.Increment(ref totalErrors);
        else Interlocked.Increment(ref totalWarnings);
        entries.Enqueue(error);
        while (entries.Count > Capacity && entries.TryDequeue(out _)) { }
    }

    public IReadOnlyList<LoggedError> Newest(int count) => entries.Reverse().Take(count).ToList();
}

/// <summary>Feeds <see cref="RecentErrors"/>: errors from anywhere, warnings from the app's own code and from ASP.NET hosting.</summary>
internal sealed class RecentErrorsLoggerProvider(RecentErrors errors) : ILoggerProvider
{
    public ILogger CreateLogger(string categoryName) => new Logger(errors, categoryName);
    public void Dispose() { }

    private sealed class Logger(RecentErrors errors, string category) : ILogger
    {
        private readonly bool ownCode = category.StartsWith("Lockte", StringComparison.Ordinal);

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Error || logLevel == LogLevel.Warning && ownCode;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel)) return;
            var message = formatter(state, exception);
            if (message.Length > 1000) message = message[..1000] + "…";
            errors.Add(new LoggedError(DateTimeOffset.UtcNow, logLevel, category, message,
                exception is null ? null : $"{exception.GetType().Name}: {exception.Message}"));
        }
    }
}
