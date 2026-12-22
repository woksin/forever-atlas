// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using ForeverAtlas.Addon.TooltipPrices;
using ForeverAtlas.Market;
using ForeverAtlas.Market.Prices.Current;
using ForeverAtlas.Market.Prices.SourceObservations;
using ForeverAtlas.Market.Sources.WorkspaceScans;
using ForeverAtlas.Market.Watchlist.Listing;
using ForeverAtlas.Specs.Infrastructure;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Addon.TooltipPrices;

public class when_exporting_market_price_trends : Specification
{
    const int Item = 123;
    readonly DateTimeOffset _now = new(2031, 6, 8, 12, 0, 0, TimeSpan.Zero);
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly MarketKey _market = new("eu-pve-alliance");
    readonly InMemoryReadModels _models = new();

    void Establish() => _models.SetRows(new WatchlistEntry(new(Guid.NewGuid()), _workspace, _market, Item, null, null, _now));

    [Theory]
    [InlineData(949, -1)]
    [InlineData(950, 0)]
    [InlineData(1050, 0)]
    [InlineData(1051, 1)]
    public async Task should_apply_the_inclusive_band_with_the_current_day_as_the_third_day(long copper, int expected)
    {
        _models.SetRows(Scan(_workspace, _market, Own(Point(-2, 1000), Point(-1, 1000), Point(0, copper))));

        (await Export()).Trend.ShouldEqual((int?)expected);
    }

    [Theory]
    [InlineData(1, 101, 106, 1)] // Rounding the 100.5 median up would incorrectly make 106 neutral.
    [InlineData(90, 150, 107, 0)] // The current day's ask raises the median to 103.5.
    public async Task should_compare_to_the_exact_median_including_the_current_ask(long first, long third, long current, int expected)
    {
        _models.SetRows(Scan(_workspace, _market, Own(Point(-3, first), Point(-2, 100), Point(-1, third), Point(0, current))));

        (await Export()).Trend.ShouldEqual((int?)expected);
    }

    [Fact]
    public async Task should_omit_trend_with_only_two_dated_priced_days_in_the_window()
    {
        var undated = Point(-2, 1000) with { MedianCopper = null };
        var sameDay = Point(0, 1000) with { ObservedAt = _now.AddHours(-1) };
        _models.SetRows(Scan(_workspace, _market, Own(Point(-8, 1000), undated, Point(-1, 1000), sameDay, Point(0, 1100))));

        var price = await Export();

        price.Trend.ShouldBeNull();
    }

    [Fact]
    public async Task should_compare_the_ask_only_to_asks_from_its_provider_workspace_and_market()
    {
        var selected = Own(Point(-2, 1000), Point(-1, 1000), Point(0, 1051));
        var other = Own(Point(-4, 2000), Point(-3, 2000), Point(-2, 2000));
        _models.SetRows(Scan(_workspace, _market, selected, other with { ProviderId = "auctioneer-classic-era-scan" }),
            Scan(WorkspaceId.New(), _market, other), Scan(_workspace, new("us-pve-alliance"), other));

        (await Export()).Trend.ShouldEqual((int?)1);
    }

    async Task<TooltipPriceRow> Export() => (await new TooltipPriceRows(_models, _workspace, _market)
        .Load(new([], [], [], _now), _now, TestContext.Current.CancellationToken)).Single();

    PricePoint Point(int day, long copper) => new(_now.AddDays(day), copper, 5000);

    static WorkspaceItemScan Scan(WorkspaceId workspace, MarketKey market, params AuctionSourceObservation[] sources) =>
        new(WorkspaceScanItemId.For(workspace, market, Item), workspace, market, Item, sources);

    static AuctionSourceObservation Own(params PricePoint[] window) => new("auctionator-scan", false, "test-scope", "1",
        FactTypes.Observed, window[^1].ObservedAt, window[0].ObservedAt, window[^1].ObservedAt, window[^1].AskCopper, 5000, 10, window);
}
