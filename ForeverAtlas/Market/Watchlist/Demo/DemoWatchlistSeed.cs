using ForeverAtlas.Accounts.Import.Demo;
using ForeverAtlas.Market.Providers.Fixture;
using static ForeverAtlas.Professions.Catalog.SyntheticCatalog;

namespace ForeverAtlas.Market.Watchlist.Demo;

/// <summary>The demo workspace's watched item and its alert threshold.</summary>
public sealed class DemoWatchlistSeed : IDemoSeed
{
    public int Position => 720;

    public Task<IEnumerable<EventForEventSourceId>> Seed(DemoSeedContext context) => Task.FromResult(Events(context));

    static IEnumerable<EventForEventSourceId> Events(DemoSeedContext context)
    {
        var marketKey = FixtureMarketProvider.HordeMarket.Scope.Key;
        var workspace = context.Workspace;
        var watch = WatchlistEntryId.For(workspace, marketKey, SilkCloth);
        yield return new(watch, new ItemAddedToWatchlist(workspace, marketKey, SilkCloth));
        yield return new(watch, new WatchlistAlertThresholdSet(workspace, marketKey, SilkCloth, 350, null));
    }
}
