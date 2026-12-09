using ForeverAtlas.Forecasting.Backtests.Cancelling;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Forecasting.Backtests.Listing;

public enum BacktestStatus
{
    Requested,
    Completed,
    Failed,
    Cancelled
}

/// <summary>
/// A backtest run with its request and, when finished, its metrics. Failed and cancelled runs remain visible.
/// </summary>
[ReadModel]
public record BacktestRun(
    BacktestId Id,
    WorkspaceId WorkspaceId,
    ForecastSeriesKey Market,
    IEnumerable<PriceItemKey> Items,
    ForecastHorizon Horizon,
    DateTimeOffset From,
    DateTimeOffset To,
    IEnumerable<string> Models,
    DateTimeOffset RequestedAt,
    BacktestStatus Status,
    BacktestFailureReason? FailureReason,
    IEnumerable<BacktestItemResult> ItemResults,
    IEnumerable<BacktestModelSummary> ModelSummaries,
    bool IsFixture,
    string? SourceLabel)
{
    public static BacktestRun? Reduce(WorkspaceItemRemoved removed, BacktestRun? current) => null;
    public static BacktestRun? Reduce(BacktestRemovedWithWorkspace removed, BacktestRun? current) => null;

    public static ISubject<IEnumerable<BacktestRun>> BacktestsInWorkspace(WorkspaceId workspaceId, IReadModels readModels) =>
        readModels.Observe<BacktestRun>(run => run.WorkspaceId == workspaceId);

    public static async Task<BacktestRun?> BacktestByIdInWorkspace(BacktestId id, WorkspaceId workspaceId, IReadModels readModels) =>
        await readModels.GetInstanceById<BacktestRun>(id.Value) is { } run && run.WorkspaceId == workspaceId ? run : null;

    public static BacktestRun Reduce(BacktestRequested requested, BacktestRun? current, EventContext context) =>
        current ?? new(
            new BacktestId(Guid.Parse(context.EventSourceId.Value)),
            requested.WorkspaceId,
            new(requested.Market?.Value ?? string.Empty),
            requested.Items,
            requested.Horizon,
            requested.From,
            requested.To,
            requested.Models,
            context.Occurred,
            BacktestStatus.Requested,
            null,
            [],
            [],
            false,
            null);

    public static BacktestRun? Reduce(BacktestCompleted completed, BacktestRun? current) =>
        current is not { Status: BacktestStatus.Requested } ? current : current with
        {
            Status = BacktestStatus.Completed,
            ItemResults = completed.Items,
            ModelSummaries = completed.Models,
            IsFixture = completed.IsFixture,
            SourceLabel = completed.SourceLabel
        };

    public static BacktestRun? Reduce(BacktestCancelled cancelled, BacktestRun? current) =>
        current is not { Status: BacktestStatus.Requested } ? current : current with { Status = BacktestStatus.Cancelled };

    public static BacktestRun? Reduce(BacktestFailed failed, BacktestRun? current) =>
        current is not { Status: BacktestStatus.Requested } ? current : current with
        {
            Status = BacktestStatus.Failed,
            FailureReason = failed.Reason
        };
}
