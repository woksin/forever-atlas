using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Forecasting.Backtests;

/// <summary>
/// A backtest was asked for. The period and the model versions are part of the request, so a result cannot be
/// presented for a different window than the one that was run.
/// </summary>
[OwnedBy(EventOwnership.CarriesWorkspace)]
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
[OwnedBy(EventOwnership.ViaSource)]
[EventType("backtest-completed")]
public record BacktestCompleted(
    IEnumerable<BacktestItemResult> Items,
    IEnumerable<BacktestModelSummary> Models,
    bool IsFixture,
    string SourceLabel);

[OwnedBy(EventOwnership.ViaSource)]
[EventType("backtest-failed")]
public record BacktestFailed(BacktestFailureReason Reason);

/// <summary>
/// Result for one series. The window is the data that was actually available, which can be shorter than the period asked for.
/// </summary>
/// <param name="Item">The item.</param>
/// <param name="ItemName">Display name of the item.</param>
/// <param name="HistoryFound">False when the source had no history for the item.</param>
/// <param name="WindowStart">First observation used.</param>
/// <param name="WindowEnd">Last observation used.</param>
/// <param name="Observations">Observations in the window, aggregated ones included.</param>
/// <param name="MissingPrices">Observations without a price.</param>
/// <param name="Cutoffs">Cutoffs attempted.</param>
/// <param name="Evaluated">Cutoffs with forecasts and a realized price.</param>
/// <param name="InsufficientHistory">Cutoffs skipped for short history.</param>
/// <param name="StaleData">Cutoffs skipped for stale data.</param>
/// <param name="NoObservations">Cutoffs skipped without observations.</param>
/// <param name="MissingRealized">Cutoffs skipped without a realized price, also when only an aggregate was there.</param>
/// <param name="Scores">One score per model.</param>
/// <param name="AggregatedObservations">
/// How many of the observations are hourly or daily medians of pruned observations. They can be part of a model's history
/// but are never scored as realized prices. Null on results recorded before this was counted.
/// </param>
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
    IEnumerable<ModelScore> Scores,
    int? AggregatedObservations = null);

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
