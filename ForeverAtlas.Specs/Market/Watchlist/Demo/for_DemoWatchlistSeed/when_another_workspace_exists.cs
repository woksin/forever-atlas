using ForeverAtlas.Market.Providers.Fixture;
using ForeverAtlas.Market.Watchlist;
using ForeverAtlas.Market.Watchlist.Demo;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;
using static ForeverAtlas.Professions.Catalog.SyntheticCatalog;

namespace ForeverAtlas.Specs.Market.Watchlist.Demo.for_DemoWatchlistSeed;

public class when_another_workspace_exists : a_demo_seed_context
{
    EventForEventSourceId[] _events = [];

    async Task Because() => _events = [.. await new DemoWatchlistSeed().Seed(context)];

    [Fact] public void should_not_target_the_other_workspaces_watch_entry() =>
        _events.Select(entry => entry.EventSourceId.ToString())
            .ShouldNotContain(WatchlistEntryId.For(otherWorkspace, FixtureMarketProvider.HordeMarketKey, SilkCloth).ToString());

    [Fact] public void should_not_name_the_other_workspace_in_any_event() =>
        _events.Select(entry => entry.Event).OfType<ItemAddedToWatchlist>().Any(added => added.WorkspaceId == otherWorkspace).ShouldBeFalse();
}
