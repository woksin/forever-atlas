using ForeverAtlas.Market;
using ForeverAtlas.Market.Deals.BuyRules;
using ForeverAtlas.Market.Deals.BuyRules.Setting;
using ForeverAtlas.Market.Deals.Preferences;
using ForeverAtlas.Market.Deals.Setting;
using ForeverAtlas.Market.Portfolio;
using ForeverAtlas.Market.Prices;
using ForeverAtlas.Market.Providers;
using ForeverAtlas.Market.Providers.Fixture;
using ForeverAtlas.Market.Selling.Fees;
using ForeverAtlas.Market.Selling.Preferences;
using ForeverAtlas.Market.Selling.Thresholds;
using ForeverAtlas.Market.Sources.Refreshing;
using ForeverAtlas.Market.Watchlist;
using ForeverAtlas.Market.Watchlist.SettingWantedItem;
using ForeverAtlas.Workspaces;
using static ForeverAtlas.Accounts.Import.DemoAccountFixture;
using static ForeverAtlas.Professions.Catalog.SyntheticCatalog;

namespace ForeverAtlas.Accounts.Import.Demo;

internal static class DemoMarket
{
    internal static IEnumerable<EventForEventSourceId> Events(WorkspaceId workspace, DateTimeOffset now)
    {
        var market = FixtureMarketProvider.HordeMarket;
        var marketKey = market.Scope.Key;
        var thresholds = DealThresholds.Default with { BelowTypicalPercent = 65, MinimumProfitCopper = 100, ShowStale = true };
        yield return new(DealPreferencesId.For(workspace), new DealThresholdsSet(thresholds));
        yield return new(DealPreferencesId.For(workspace),
            new AuctionBuyRuleSet(new(new(SilkCloth, null, null), BuyRule.EarlierTypical, null, 6_000, 10, "craft")));
        var sell = SellPreferencesId.For(workspace);
        yield return new(sell, new SellMarketFeesChanged(marketKey.Value, 500, null, "Sample auction fees"));
        yield return new(sell, new SellThresholdsSet(new(24, ConfidenceClasses.Medium, true)));
        var watch = WatchlistEntryId.For(workspace, marketKey, SilkCloth);
        yield return new(watch, new ItemAddedToWatchlist(workspace, marketKey, SilkCloth));
        yield return new(watch, new WatchlistAlertThresholdSet(workspace, marketKey, SilkCloth, 350, null));
        // Player preferences in the demo only; the two items and their observations already exist in the fixture.
        yield return new(workspace, new WantedItemSet(CharacterId.For(workspace, Alias, Aster), Wand, 30, null));
        yield return new(workspace, new WantedItemSet(CharacterId.For(workspace, Alias, Ember), BoltOfMageweave, null, null));
        var position = PositionId.For(workspace, marketKey, SilkCloth);
        yield return new(position, new ManualTradeRecorded(workspace, marketKey, SilkCloth, "Silk Cloth", TradeSide.Buy,
            20, 250, 0, now.AddDays(-6), "Sample purchase"));
        yield return new(position, new ManualTradeRecorded(workspace, marketKey, SilkCloth, "Silk Cloth", TradeSide.Sell,
            8, 600, 240, now.AddDays(-3), "Sample sale"));

        // Old enough to exercise Today's refresh advice, but within the deal finder's sample max age.
        var scanAt = now.AddHours(-4);
        var batch = new MarketBatch(market, scanAt, FixtureMarketProvider.SchemaVersion,
        [
            Quotes((SilkCloth, "Silk Cloth", ItemCategories.Material), (800, 300), scanAt),
            Quotes((MageweaveCloth, "Mageweave Cloth", ItemCategories.Material), (900, 850), scanAt),
            Quotes((BoltOfSilk, "Bolt of Silk Cloth", ItemCategories.Material), (1_800, 1_750), scanAt),
            Quotes((BoltOfMageweave, "Bolt of Mageweave", ItemCategories.Material), (4_000, 3_900), scanAt),
            Quotes((SilkenThread, "Silken Thread", ItemCategories.Material), (650, 600), scanAt),
            Quotes((BlackMageweaveVest, "Black Mageweave Vest", ItemCategories.Gear), (36_000, 35_000), scanAt),
            Quotes((Wand, DemoObservations.WandName, ItemCategories.Gear), (120, 30), scanAt)
        ]);
        var source = new FixtureMarketProvider().Descriptor;
        foreach (var observation in MarketBatchTranslation.Translate(source, MarketBatchValidation.Validate(batch, now)))
        {
            yield return observation;
        }
    }

    static ItemSnapshots Quotes((int Id, string Name, string Category) item, (long Earlier, long Latest) prices, DateTimeOffset scanAt)
    {
        var (earlier, latest) = prices;
        return new(item.Id, item.Name, item.Category,
        [
            .. Enumerable.Range(1, 7).Reverse().Select(day => new ObservedSnapshot(scanAt.AddDays(-day), earlier, earlier, 12, 60, null)),
            new(scanAt, latest, latest, 10, 50, [new(latest, 25, 5), new(latest + 50, 25, 5)])
        ]);
    }
}
