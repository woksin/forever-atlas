using ForeverAtlas.Forecasting.Backtests;
using ForeverAtlas.Market.Analytics;
using ForeverAtlas.Market.Opportunities.Candidates;
using ForeverAtlas.Market.Opportunities.Fixture;

namespace ForeverAtlas.Market.Opportunities.Backtesting;

internal sealed class OpportunityBacktests(MarketAnalyticsStore analytics, OpportunityFixtureSource source, BacktestStore store)
{
    internal async Task<OpportunityCalibration> Describe(OpportunityCandidate row, CancellationToken cancellationToken)
    {
        const int minimum = WalkForward.MinimumEvaluatedForVerdict;
        if (!row.IsFixture) return new("V1Only", minimum);
        if (!analytics.IsAvailable) return new("AnalyticsUnavailable", minimum);
        if (!FixtureReplay.IsPermitted || source.Calibration is not { } fixture ||
            source.Find(row.MarketKey, row.ItemId) is not { } sample || sample.Sample != fixture.Sample)
            return new("NoFixtureScore", minimum);

        var outcomes = FixtureReplay.Run(fixture, row.MarketKey, row.ItemId);
        if (outcomes.Length == 0) return new("NoFixtureScore", minimum);
        var scorecard = FixtureReplay.Score(outcomes);
        var recorded = await store.Record(row.WorkspaceId, row.MarketKey, row.ItemId, fixture.Version, scorecard, outcomes, cancellationToken);
        return recorded is null ? new("NoFixtureScore", minimum) : new("FixtureOnly", minimum, recorded);
    }
}
