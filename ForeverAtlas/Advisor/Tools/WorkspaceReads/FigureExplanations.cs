using ForeverAtlas.Inventory.Holdings;

namespace ForeverAtlas.Advisor.Tools.WorkspaceReads;

internal sealed partial class WorkspaceReads
{
    const string NoFigure = "No matching figure in the granted workspace.";

    internal Task<FigureExplanation> ExplainFigure(WorkspaceToolScope scope, FigureId figure, CancellationToken token)
    {
        var asOf = _clock.GetUtcNow();
        return figure.Kind switch
        {
            FigureKind.LedgerPace or FigureKind.FarmRate => ExplainFeasibility(scope, figure, asOf, token),
            FigureKind.StorageSpace or FigureKind.StorageVendor or FigureKind.StorageVendorTotal or FigureKind.StorageConsolidation =>
                ExplainStorage(scope, figure, asOf, token),
            FigureKind.LevelingEta => ExplainLeveling(scope, figure, asOf, token),
            FigureKind.ScorecardAdvice or FigureKind.ScorecardLoot => ExplainScorecard(scope, figure, asOf, token),
            FigureKind.SharedMarket => Task.FromResult(UnknownFigure(figure.Value, asOf, "Shared market evidence is not attributable to this workspace.")),
            _ => Task.FromResult(UnknownFigure(figure.Value, asOf, NoFigure))
        };
    }

    static FigureExplanation UnknownFigure(string id, DateTimeOffset asOf, string reason) =>
        new(id, Knowledge.Unknown, reason, asOf, null, null, [], []);

    static FigureSource SourceAge(string label, DateTimeOffset asOf, DateTimeOffset? observedAt) =>
        SourceAge(label, asOf, observedAt, observedAt);

    static FigureSource SourceAge(string label, DateTimeOffset asOf, IEnumerable<DateTimeOffset?> times)
    {
        var dated = times.Aggregate((Oldest: (DateTimeOffset?)null, Newest: (DateTimeOffset?)null), (range, at) =>
            at is null ? range : (range.Oldest is null || at < range.Oldest ? at : range.Oldest, range.Newest is null || at > range.Newest ? at : range.Newest));
        return SourceAge(label, asOf, dated.Oldest, dated.Newest);
    }

    static FigureSource SourceAge(string label, DateTimeOffset asOf, DateTimeOffset? oldest, DateTimeOffset? newest) =>
        new(Clip(label), oldest, newest, (asOf - oldest)?.TotalSeconds, (asOf - newest)?.TotalSeconds);
}

internal sealed record FigureExplanation(string FigureId, string Knowledge, string? Reason, DateTimeOffset AsOf, bool? IsDemo,
    object? Inputs, FigureSource[] UntrustedSources, string[] Assumptions);

internal sealed record FigureSource(string Label, DateTimeOffset? OldestObservedAt, DateTimeOffset? NewestObservedAt,
    double? OldestAgeSeconds, double? NewestAgeSeconds);
