using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Forecasting.Backtests;

/// <summary>
/// A backtest was asked for. The period and the model versions are part of the request, so a result cannot be
/// presented for a different window than the one that was run.
/// </summary>
[EventType("backtest-requested")]
public record BacktestRequested(
    WorkspaceId WorkspaceId,
    MarketKey Market,
    IEnumerable<PriceItemKey> Items,
    ForecastHorizon Horizon,
    DateTimeOffset From,
    DateTimeOffset To,
    IEnumerable<string> Models);

/// <summary>
/// Metrics of a finished backtest. Holds aggregates only, never the observed prices; every model is included,
/// also those that did no better than naive.
/// </summary>
[EventType("backtest-completed")]
public record BacktestCompleted(
    IEnumerable<BacktestItemResult> Items,
    IEnumerable<BacktestModelSummary> Models,
    bool IsFixture,
    string SourceLabel);

[EventType("backtest-failed")]
public record BacktestFailed(BacktestFailureReason Reason);

/// <summary>
/// Result for one series. The window is the data that was actually available, which can be shorter than the period asked for.
/// </summary>
public record BacktestItemResult(
    PriceItemKey Item,
    string ItemName,
    bool HistoryFound,
    DateTimeOffset? WindowStart,
    DateTimeOffset? WindowEnd,
    int Observations,
    int MissingPrices,
    int Cutoffs,
    int Evaluated,
    int InsufficientHistory,
    int StaleData,
    int NoObservations,
    int MissingRealized,
    IEnumerable<ModelScore> Scores);

/// <summary>
/// One model across all series of the run. Relative error is averaged over evaluated cutoffs so series with
/// different price levels can be combined.
/// </summary>
public record BacktestModelSummary(
    string ModelId,
    string ModelVersion,
    string ModelName,
    bool IsBaseline,
    int SeriesWithVerdict,
    int SeriesBeatingNaive,
    int Evaluated,
    double? MeanRelativeError,
    double? NaiveMeanRelativeError,
    double? IntervalCoverage);
