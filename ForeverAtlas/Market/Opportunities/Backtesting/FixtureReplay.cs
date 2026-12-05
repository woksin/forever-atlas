using ForeverAtlas.Forecasting.Backtests;
using ForeverAtlas.Market.Opportunities.Features;
using ForeverAtlas.Market.Opportunities.Fixture;
using ForeverAtlas.Market.Opportunities.Sources;
using ForeverAtlas.Market.Providers;
using ForeverAtlas.Market.Selling.Outcomes;

namespace ForeverAtlas.Market.Opportunities.Backtesting;

public sealed record OpportunityCalibration(string Status, int MinimumPairedCutoffs, ReplayScorecard? Scorecard = null);

public sealed record ReplayScorecard(int Cutoffs, int Paired, int WarmingUp, int Unfilled, int MissingRealized,
    decimal? RefillV1Mae, decimal? RefillReplayMae, decimal? SellThroughV1Mae, decimal? SellThroughReplayMae, bool Improves);

internal sealed record ReplayCutoff(DateTimeOffset Cutoff, string SnapshotId, string Status, long? AcquiredUnits = null,
    long? CostCopper = null, ReplayPair? Refill = null, ReplayPair? SellThrough = null);

internal sealed record ReplayPair(decimal V1, decimal Replay, decimal Actual);

internal static class FixtureReplay
{
    internal const string ModelVersion = "opportunity-replay-v1";
    internal const string Source = "market-reset-fixture";
    const int PositionUnits = 40;
    const long TargetCopper = 14_900;
    const int EligibleDemand = 200;
    const int ShareBasisPoints = 1_000;
    static readonly TimeSpan _horizon = TimeSpan.FromHours(2);
    static readonly FeatureParameters _parameters = new();

    internal static bool IsPermitted => SourceRights.CanPersist(new(Source), SourceCapabilities.AggregateDepth) &&
        SourceRights.CanPersist(new(Source), SourceCapabilities.ObservedAt) &&
        SourceRights.CanPersist(new(Source), SourceCapabilities.ExecutableLots) &&
        SourceRights.CanPersist(new(Source), SourceCapabilities.DerivedPersistence);

    internal static ReplayCutoff[] Run(FixtureCalibration fixture, MarketKey market, MarketItemId item)
    {
        if (!IsPermitted || fixture.Books.Length is < 2 or > WalkForward.MaxCutoffs) return [];
        var books = Enumerable.Range(0, fixture.Books.Length).Select(index => CreateBook(fixture, market, item, index)).ToArray();
        return WalkForward.Windows(books[0].At, books[^1].At, _horizon, _horizon)
            .Select((window, index) => Evaluate(books, index, window.Cutoff)).ToArray();
    }

    internal static ReplayScorecard Score(IReadOnlyList<ReplayCutoff> outcomes)
    {
        var paired = outcomes.Where(row => row.Refill is not null && row.SellThrough is not null).ToArray();
        var refill = Errors(paired.Select(row => row.Refill!));
        var sales = Errors(paired.Select(row => row.SellThrough!));
        var improves = paired.Length >= WalkForward.MinimumEvaluatedForVerdict && refill.Replay < refill.V1 && sales.Replay < sales.V1;
        return new(outcomes.Count, paired.Length, Count("WarmingUp"), Count("Unfilled"), Count("MissingRealized"),
            refill.V1, refill.Replay, sales.V1, sales.Replay, improves);

        int Count(string status) => outcomes.Count(outcome => outcome.Status == status);
    }

    static ReplayCutoff Evaluate(ReplayBook[] books, int index, DateTimeOffset cutoff)
    {
        var book = books[index];
        var snapshot = book.Book.Observation.Evidence.SnapshotId;
        var buy = AcquisitionWalker.Walk(book.Book.Observation, AcquisitionStrategy.FixedQuantity, PositionUnits, cutoff);
        if (buy.Fill is not { UnfilledUnits: 0 } fill) return new(cutoff, snapshot, "Unfilled");

        var predictions = Predict(books.Take(index + 1).Where(row => row.KnownAt <= cutoff).ToArray(), fill.Units);
        if (predictions is null) return new(cutoff, snapshot, "WarmingUp", fill.Units, fill.CostCopper);

        // Outcome labels are read only after both decisions have been made. A missing sale label isn't zero sales.
        var end = books[index + 1];
        if (RefillInWindow(book, end) is not { } refill || end.PriorPositionUnitsSold is not { } sold)
            return new(cutoff, snapshot, "MissingRealized", fill.Units, fill.CostCopper);
        return new(cutoff, snapshot, "Paired", fill.Units, fill.CostCopper,
            new(predictions.V1Refill, predictions.ReplayRefill, refill), new(predictions.V1Sold, predictions.ReplaySold, sold));
    }

    static Predictions? Predict(ReplayBook[] known, long positionUnits)
    {
        var refill = known.Zip(known.Skip(1), RefillInWindow).OfType<decimal>().ToArray();
        var observedSales = known.Select(row => row.PriorPositionUnitsSold).OfType<int>().ToArray();
        if (Math.Min(refill.Length, observedSales.Length) < AuctionOutcomeHistory.Minimum) return null;
        if (RefillModelV1.Estimate(known.Select(row => row.Book).ToArray(), TargetCopper, _parameters) is not { } v1Rate) return null;

        var v1Refill = v1Rate * (decimal)_horizon.TotalHours;
        var ahead = Math.Max(0, known[^1].Book.DepthBelow(TargetCopper) - positionUnits);
        var v1Sold = RefillModelV1.SellableUnits(positionUnits, EligibleDemand, ahead, v1Refill, ShareBasisPoints)!.Value;
        return new(v1Refill, Median(refill.TakeLast(AuctionOutcomeHistory.Minimum)), v1Sold,
            Median(observedSales.TakeLast(AuctionOutcomeHistory.Minimum).Select(units => (decimal)units)));
    }

    static decimal? RefillInWindow(ReplayBook start, ReplayBook end) => end.At - start.At == _horizon &&
        RefillModelV1.Estimate([start.Book, end.Book], TargetCopper, _parameters) is { } rate
            ? rate * (decimal)_horizon.TotalHours : null;

    static decimal Median(IEnumerable<decimal> values)
    {
        var sorted = values.Order().ToArray();
        return (sorted[(sorted.Length - 1) / 2] + sorted[sorted.Length / 2]) / 2;
    }

    static (decimal? V1, decimal? Replay) Errors(IEnumerable<ReplayPair> pairs)
    {
        var rows = pairs.ToArray();
        return rows.Length == 0 ? (null, null) :
            (rows.Average(row => Math.Abs(row.V1 - row.Actual)), rows.Average(row => Math.Abs(row.Replay - row.Actual)));
    }

    static ReplayBook CreateBook(FixtureCalibration fixture, MarketKey market, MarketItemId item, int index)
    {
        var row = fixture.Books[index];
        var at = fixture.Start + _horizon * index;
        var evidence = new BookEvidence(new(Source), $"{fixture.Version}/{index}", "synthetic-v1", at,
            at.AddMinutes(row.RetrievalDelayMinutes), at + _horizon);
        var book = new RawOrderBook(market, item, evidence, BookCoverage.Complete, LotExecutionMode.DivisibleUnits, true,
            [new(8_000, row.CheapUnits), new(15_000, 25)], null, DivisibleOwnershipVerified: true).Normalize();
        return new(new(book), row.PriorPositionUnitsSold);
    }

    sealed record ReplayBook(FeatureBook Book, int? PriorPositionUnitsSold)
    {
        internal DateTimeOffset At => Book.At;
        internal DateTimeOffset KnownAt => Book.Observation.Evidence.RetrievedAt;
    }

    sealed record Predictions(decimal V1Refill, decimal ReplayRefill, decimal V1Sold, decimal ReplaySold);
}
