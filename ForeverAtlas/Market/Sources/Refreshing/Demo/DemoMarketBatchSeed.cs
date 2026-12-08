using ForeverAtlas.Accounts.Import.Demo;
using ForeverAtlas.Market.Providers;
using ForeverAtlas.Market.Providers.Fixture;
using static ForeverAtlas.Accounts.Import.DemoAccountFixture;
using static ForeverAtlas.Professions.Catalog.SyntheticCatalog;

namespace ForeverAtlas.Market.Sources.Refreshing.Demo;

/// <summary>The shared fixture market batch the demo's market screens read.</summary>
public sealed class DemoMarketBatchSeed : IDemoSeed
{
    public int Position => 750;

    public Task<IEnumerable<EventForEventSourceId>> Seed(DemoSeedContext context) => Task.FromResult(Events(context));

    static IEnumerable<EventForEventSourceId> Events(DemoSeedContext context)
    {
        var now = context.Now;
        // Old enough to exercise Today's refresh advice, but within the deal finder's sample max age.
        var scanAt = now.AddHours(-4);
        var batch = new MarketBatch(FixtureMarketProvider.HordeMarket, scanAt, FixtureMarketProvider.SchemaVersion,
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
