using ForeverAtlas.Market.Selling.Outcomes;

namespace ForeverAtlas.Advisor.Tools.WorkspaceReads;

internal sealed partial class WorkspaceReads
{
    public async Task<SellThroughObservations> SellThrough(WorkspaceToolScope scope, int page, CancellationToken token)
    {
        var history = await First(AuctionOutcomeHistory.AuctionOutcomesInWorkspace(scope.WorkspaceId, null, null, _models, _clock), token);
        var rows = history.Rows.OrderBy(row => row.Key, StringComparer.Ordinal).Select(row => Outcome(row, history.MinimumOutcomes));
        return new(history.WindowDays, history.MinimumOutcomes,
            Observations(rows, page, new("Forever Atlas observed Journalator auction outcomes", _clock.GetUtcNow())));
    }

    static SellThroughObservation Outcome(ObservedItemOutcomes row, int minimumOutcomes)
    {
        var thresholdState = row.SampleSize < minimumOutcomes ? "BelowThreshold" : row.ItemId is null ? "UnidentifiedItem" : "Met";
        var expiry = thresholdState == "Met" ? row.ExpiryEstimate : null;
        return new(row.ItemId, ClipText(row.ItemName), row.Sold, row.Expired, row.Cancelled, row.SampleSize, thresholdState,
            expiry is not null ? row.SellThrough : null, expiry);
    }
}

public sealed record SellThroughObservations(int WindowDays, int MinimumOutcomes, ObservationPage<SellThroughObservation> Outcomes);
public sealed record SellThroughObservation(int? ItemId, string? ItemName, int Sold, int Expired, int Cancelled, int SampleSize,
    string ThresholdState, decimal? ObservedSellThrough, decimal? ExpiryEstimate);
