using System.Text.Json;
using ForeverAtlas.Market;
using ForeverAtlas.Market.Opportunities;
using ForeverAtlas.Market.Opportunities.Features;
using ForeverAtlas.Market.Providers.Fixture;
using ForeverAtlas.Specs.Market.Opportunities.Lab.for_OpportunityScenario;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Market.Opportunities.Features.for_FeatureComputation;

public class when_assessing_a_market_change : Specification
{
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly FeatureParameters _parameters = new();
    static readonly MarketKey _market = FixtureMarketProvider.HordeMarketKey;
    static readonly MarketItemId _item = MarketItemId.For(_market, 1);
    static readonly DateTimeOffset _before = new(2026, 12, 4, 12, 0, 0, TimeSpan.Zero);
    JsonElement _vectors;

    void Establish() => _vectors = ScenarioFixtures.Read();

    [Theory]
    [InlineData("MR12", true, 10_000L, 20)]
    [InlineData("MR12", false, 8_000L, 25)]
    public void should_compare_summary_prices_without_inferring_refill(string id, bool medianAvailable, long reference, int discount)
    {
        var vector = _vectors.GetProperty("unknownCases").EnumerateArray().Single(row => row.GetProperty("id").GetString() == id);
        var coverage = Enum.Parse<BookCoverage>(vector.GetProperty("coverage").GetString()!);
        OrderBookObservation Summary(int daysAgo, long lowest, long? median)
        {
            var at = _before.AddDays(-daysAgo);
            return new RawOrderBook(_market, _item, new(FixtureMarketProvider.Id, $"summary-{daysAgo}", "fixture-v1", at, at, at.AddHours(2)),
                coverage, LotExecutionMode.Unknown, false, null, null, SummaryLowestUnitCopper: lowest,
                SummaryMedianUnitCopper: median, SummaryQuantity: 40).Normalize();
        }
        var result = At(TimeSpan.Zero, [Summary(3, 8_000, 10_000), Summary(2, 8_000, 10_000), Summary(1, 8_000, 10_000),
            Summary(0, 6_000, medianAvailable ? 8_000 : null)]);

        result.ReferenceUnitCopper.ShouldEqual((long?)reference);
        result.DiscountToReferencePercent.ShouldEqual((decimal?)discount);
        result.RefillUnitsPerHour.ShouldBeNull();
        result.Regime.ShouldEqual(MarketRegime.Unknown);
    }

    [Theory]
    [InlineData("MR13", false)]
    [InlineData("MR13", true)]
    public void should_distinguish_competing_supply_from_possible_own_relist(string id, bool own)
    {
        var episode = _vectors.GetProperty("episode");
        var interval = TimeSpan.FromMinutes(episode.GetProperty("intervalMinutes").GetInt32());
        var quantity = episode.GetProperty("previousCheapDepth").GetInt32();
        var reference = episode.GetProperty("referenceCopper").GetInt64();
        var baseline = Baseline(reference);
        // MR13's 10 remaining cheap units cannot coexist with its 15,000 minimum and an 11,000 band.
        // Exercise the specified 50% ask jump with coherent depth: all cheap units leave that band.
        var result = At(interval, [.. baseline,
            Lot(id + "/before", _before, episode.GetProperty("previousAskCopper").GetInt64(), quantity, own),
            Lot(id + "/after", _before + interval, episode.GetProperty("currentAskCopper").GetInt64(), quantity, own)]);

        result.Regime.ShouldEqual(own ? MarketRegime.OwnRelist : MarketRegime.ResetEpisode);
    }

    [Theory]
    [InlineData("MR14", 1)]
    [InlineData("MR14", 7)]
    public void should_withhold_reset_for_incomplete_books_or_an_outage(string id, int hours)
    {
        var vector = _vectors.GetProperty("unknownCases").EnumerateArray().Single(row => row.GetProperty("id").GetString() == id);
        var partial = Enum.Parse<BookCoverage>(vector.GetProperty("coverage").GetString()!);
        var interval = TimeSpan.FromHours(hours);
        var result = At(interval, [.. Baseline(10_000), Lot("prior", _before, 10_000),
            Lot("new", _before + interval, 15_000, coverage: hours == 1 ? partial : BookCoverage.Complete)]);

        result.Regime.ShouldEqual(hours == 1 ? MarketRegime.Unknown : MarketRegime.SourceOutage);
    }

    [Fact]
    public void should_end_the_live_episode_when_price_returns_to_its_reference_band_mr15()
    {
        var episode = _vectors.GetProperty("episode");
        var reference = episode.GetProperty("referenceCopper").GetInt64();
        var result = At(TimeSpan.FromHours(2), [.. Baseline(reference), Lot("prior", _before, reference),
            Lot("jump", _before.AddHours(1), episode.GetProperty("currentAskCopper").GetInt64()),
            Lot("recovered", _before.AddHours(2), reference)]);

        result.Regime.ShouldEqual(MarketRegime.Normal);
    }

    [Fact]
    public void should_classify_price_jump_with_growing_total_depth_separately_from_a_reset()
    {
        var episode = _vectors.GetProperty("episode");
        var interval = TimeSpan.FromMinutes(episode.GetProperty("intervalMinutes").GetInt32());
        var quantity = episode.GetProperty("previousCheapDepth").GetInt32();
        // Apply the fixture's jump to a book with no cheap depth to lose and twice as much stock after the jump.
        var result = At(interval, [.. Baseline(9_000),
            Lot("prior", _before, episode.GetProperty("previousAskCopper").GetInt64(), quantity),
            Lot("more", _before + interval, episode.GetProperty("currentAskCopper").GetInt64(), quantity * 2)]);

        result.Regime.ShouldEqual(MarketRegime.SupplyShock);
    }

    [Fact]
    public void should_not_publish_an_expired_ask_mr23()
    {
        var result = At(TimeSpan.FromHours(2), [.. Baseline(10_000), Lot("current", _before, 10_000)]);

        result.CurrentLowestUnitCopper.ShouldBeNull();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void should_require_evidence_on_three_distinct_utc_days(bool distinctDays)
    {
        var result = At(TimeSpan.Zero, [Lot("one", _before.AddHours(-3), 10_000),
            Lot("two", _before.AddHours(distinctDays ? -24 : -2), 10_000),
            Lot("three", _before.AddHours(distinctDays ? -48 : -1), 10_000), Lot("current", _before, 8_000)]);

        result.ReferenceUnitCopper.ShouldEqual(distinctDays ? 10_000L : (long?)null);
    }

    [Fact]
    public void should_not_count_an_unpermitted_source_as_evidence_mr24()
    {
        var scan = new RawOrderBook(_market, _item, new("unverified-provider", "unknown", "fixture-v1", _before, _before,
            _before.AddHours(2)), BookCoverage.Complete, LotExecutionMode.WholeLotOnly, true, null, []).Normalize();

        FeatureComputation.Calculate(_workspace, _market, _item, [scan], _before, _parameters).ShouldBeNull();
    }

    MarketFeatureSnapshot At(TimeSpan offset, OrderBookObservation[] books) =>
        FeatureComputation.Calculate(_workspace, _market, _item, books, _before + offset, _parameters)!.Snapshot;

    static OrderBookObservation[] Baseline(long copper) =>
        [Lot("day1", _before.AddDays(-3), copper), Lot("day2", _before.AddDays(-2), copper), Lot("day3", _before.AddDays(-1), copper)];

    static OrderBookObservation Lot(string id, DateTimeOffset at, long copper, int quantity = 40, bool own = false,
        BookCoverage coverage = BookCoverage.Complete) => new RawOrderBook(_market, _item,
            new(FixtureMarketProvider.Id, id, "fixture-v1", at, at, at.AddHours(2)), coverage, LotExecutionMode.WholeLotOnly,
            true, null, [new(id, _item, quantity, copper * quantity, own)]).Normalize();
}
