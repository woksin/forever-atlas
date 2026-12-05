using System.Globalization;
using ForeverAtlas.Diagnostics.Redaction;

namespace ForeverAtlas.Diagnostics.Bundle.Logging;

/// <summary>Remembers only the metadata of recent app warnings and errors, in memory, for support exports.</summary>
internal sealed class SupportLog(TimeProvider clock) : ILoggerProvider
{
    internal const int Capacity = 100;
    readonly Lock _gate = new();
    readonly Queue<string> _lines = new(Capacity);

    public ILogger CreateLogger(string categoryName) => new Logger(this, Source(categoryName));

    internal string[] Read()
    {
        lock (_gate) return _lines.ToArray();
    }

    public void Dispose() { }

    void Append(string source, LogLevel level, int eventId)
    {
        // Do not invoke the formatter or even retain the state, exception, scope or original category.
        // Unknown account names, paths and tokens cannot reliably be found in arbitrary messages.
        var line = string.Create(CultureInfo.InvariantCulture, $"{clock.GetUtcNow():O} {level} {source} ({eventId}) {DiagnosticsRedaction.Redacted}");
        lock (_gate)
        {
            if (_lines.Count == Capacity) _lines.Dequeue();
            _lines.Enqueue(line);
        }
    }

    static string Source(string category) => category switch
    {
        _ when category.StartsWith("ForeverAtlas.", StringComparison.Ordinal) => "app",
        _ when category.StartsWith("Cratis.", StringComparison.Ordinal) => "cratis",
        _ when category.StartsWith("Microsoft.AspNetCore.", StringComparison.Ordinal) => "web",
        _ when category.StartsWith("Microsoft.EntityFrameworkCore.", StringComparison.Ordinal) => "storage",
        _ => "other",
    };

    sealed class Logger(SupportLog owner, string source) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel is LogLevel.Warning or LogLevel.Error or LogLevel.Critical;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (IsEnabled(logLevel)) owner.Append(source, logLevel, eventId.Id);
        }
    }
}
