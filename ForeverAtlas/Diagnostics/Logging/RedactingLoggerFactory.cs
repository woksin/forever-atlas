using ForeverAtlas.Diagnostics.Redaction;

namespace ForeverAtlas.Diagnostics.Logging;

/// <summary>Projects the same safe state for every provider, before any formatter, scope or exporter sees it.</summary>
internal sealed class RedactingLoggerFactory(LoggerFactory inner) : ILoggerFactory
{
    public ILogger CreateLogger(string categoryName)
    {
        var source = Source(categoryName);
        return new Logger(inner.CreateLogger(source), source == "Microsoft.Hosting.Lifetime");
    }

    public void AddProvider(ILoggerProvider provider) => inner.AddProvider(provider);

    public void Dispose() => inner.Dispose();

    static string Source(string category) => category switch
    {
        "Microsoft.Hosting.Lifetime" => "Microsoft.Hosting.Lifetime",
        _ when InCategory(category, "ForeverAtlas") => "ForeverAtlas",
        _ when InCategory(category, "Cratis") => "Cratis",
        _ when InCategory(category, "Microsoft.AspNetCore") => "Microsoft.AspNetCore",
        _ when InCategory(category, "Microsoft.EntityFrameworkCore") => "Microsoft.EntityFrameworkCore",
        _ when InCategory(category, "ModelContextProtocol") => "ModelContextProtocol",
        _ when InCategory(category, "System.Net.Http") => "System.Net.Http",
        _ when InCategory(category, "Microsoft") => "Microsoft",
        _ when InCategory(category, "System") => "System",
        _ => "other"
    };

    static bool InCategory(string category, string source) => category.Equals(source, StringComparison.Ordinal) ||
        (category.Length > source.Length && category[source.Length] == '.' && category.StartsWith(source, StringComparison.Ordinal));

    sealed class Logger(ILogger sink, bool isLifetime) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => sink.IsEnabled(logLevel);

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel)) return;
            // Raw text (including unlabelled names/notes), event names, exceptions and original structured state
            // cannot cross the sink boundary. In particular, do not evaluate the caller's formatter.
            var safe = state is ReviewedDiagnostic diagnostic ? diagnostic.Redact() :
                ListeningAddress(eventId, state) ?? DiagnosticsRedaction.WithholdUntrustedText();
            sink.Log(logLevel, new EventId(eventId.Id), safe, null, static (message, _) => message);
        }

        string? ListeningAddress<TState>(EventId eventId, TState state)
        {
            // Development tooling uses the framework's startup marker to detect the listener.
            if (!isLifetime || eventId.Id != 14 || eventId.Name != "ListeningOnAddress" ||
                state is not IReadOnlyList<KeyValuePair<string, object?>> values || values.Count != 2 ||
                values[0] is not { Key: "address", Value: string address }) return null;
            if (!Uri.TryCreate(address, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https") ||
                (uri.Host != "localhost" && uri.HostNameType is not (UriHostNameType.IPv4 or UriHostNameType.IPv6)) ||
                uri.PathAndQuery != "/" || uri.UserInfo.Length > 0 || uri.Fragment.Length > 0) return null;
            return DiagnosticsRedaction.RedactText($"Now listening on: {uri.GetLeftPart(UriPartial.Authority)}", []);
        }
    }
}
