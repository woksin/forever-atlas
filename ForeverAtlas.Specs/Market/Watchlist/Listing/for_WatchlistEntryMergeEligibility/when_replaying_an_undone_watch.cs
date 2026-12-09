using Cratis.Chronicle.Testing.ReadModels;
using ForeverAtlas.Market;
using ForeverAtlas.Market.Watchlist;
using ForeverAtlas.Market.Watchlist.Listing;
using ForeverAtlas.Market.Watchlist.OrganizingItem;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Market.Watchlist.Listing.for_WatchlistEntryMergeEligibility;

public class when_replaying_an_undone_watch : Specification
{
    readonly ReadModelScenario<WatchlistEntryMergeEligibility> _scenario = new();
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly MarketKey _market = new("eu/demo/alliance");
    (bool AfterThresholdChange, bool AfterReAdd) _exists;

    void Because()
    {
        const int readdedItemId = 456;
        var undone = CollectUndoHistory(123);
        var readded = CollectUndoHistory(readdedItemId);
        _scenario.CollectEventsFor(readded, [new ItemAddedToWatchlist(_workspace, _market, readdedItemId)]);

        _exists = (Exists(undone), Exists(readded));
    }

    void Destroy() => _scenario.Dispose();

    [Fact]
    public void should_only_block_the_merge_for_the_readded_item() => _exists.ShouldEqual((false, true));

    WatchlistEntryId CollectUndoHistory(int itemId)
    {
        var entryId = WatchlistEntryId.For(_workspace, _market, itemId);
        _scenario.CollectEventsFor(entryId, [
            new ItemAddedToWatchlist(_workspace, _market, itemId),
            new WatchlistItemOrganized(_workspace, _market, itemId, new([], [])),
            new WatchlistItemOrganized(_workspace, _market, itemId, null),
            new WatchlistAlertThresholdSet(_workspace, _market, itemId, 100, null)
        ]);
        return entryId;
    }

    bool Exists(WatchlistEntryId id) => _scenario.InstanceForEventSourceId(id)?.Exists == true;
}
