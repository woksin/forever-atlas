using ForeverAtlas.Diagnostics.Logging;
using Microsoft.Extensions.Logging;

namespace ForeverAtlas.Specs.Diagnostics.Logging.for_RedactingLoggerFactory;

public class when_logging_private_data : Specification
{
    const string PrivateData = "Unseen player wrote an unlabelled private note";
    RecordingProvider _provider;
    bool _formatterWasCalled;

    void Establish() => _provider = new();

    void Because()
    {
        using var logs = new RedactingLoggerFactory(new LoggerFactory([_provider]));
        var logger = logs.CreateLogger("Cratis.Chronicle." + PrivateData);
        using var scope = logger.BeginScope(PrivateData);
        logger.Log(LogLevel.Warning, new EventId(42, PrivateData), PrivateData, new InvalidOperationException(PrivateData), (message, _) =>
        {
            _formatterWasCalled = true;
            return message;
        });
    }

    [Fact] void should_not_pass_private_details_to_any_provider() =>
        _provider.Values.Any(value => value?.Contains(PrivateData, StringComparison.Ordinal) == true).ShouldBeFalse();

    [Fact] void should_not_evaluate_a_formatter_over_private_state() => _formatterWasCalled.ShouldBeFalse();

    sealed class RecordingProvider : ILoggerProvider, ILogger
    {
        public List<string?> Values { get; } = [];

        public ILogger CreateLogger(string categoryName)
        {
            Values.Add(categoryName);
            return this;
        }

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull
        {
            Values.Add(state.ToString());
            return null;
        }

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            Values.AddRange([eventId.Name, state?.ToString(), exception?.Message, formatter(state, exception)]);

        public void Dispose() { }
    }
}
