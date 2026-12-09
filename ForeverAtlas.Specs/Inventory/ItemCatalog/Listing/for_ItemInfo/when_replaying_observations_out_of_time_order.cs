using Cratis.Chronicle.Testing.ReadModels;
using ForeverAtlas.Inventory.ItemCatalog;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Inventory.ItemCatalog.Listing.for_ItemInfo;

public class when_replaying_observations_out_of_time_order : Specification
{
    readonly ReadModelScenario<ItemInfo> _scenario = new();
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly DateTimeOffset _latestAt = new(2025, 12, 4, 12, 0, 0, TimeSpan.Zero);
    ItemInfoId _id = null!;
    ItemInfo _item = null!;

    void Establish()
    {
        _id = ItemInfoId.For(_workspace, 13463);
        var old = new ItemInfoObservation(13463, _latestAt.AddMinutes(-1), "Traumblatt", 1, VendorSellCopper: 100);
        var latest = new ItemInfoObservation(13463, _latestAt, "Dreamfoil", 1);
        _scenario.Given.ForEventSource(_id).Events(new ItemInfoObserved(_workspace, old),
            new ItemInfoObserved(_workspace, latest), new ItemInfoObserved(_workspace, old));
    }

    void Because() => _item = _scenario.InstanceForEventSourceId(_id)!;

    void Destroy() => _scenario.Dispose();

    [Fact]
    public void should_keep_the_newest_observation_without_backfilling_unknown_fields() => _item.Observation.ShouldEqual(
        new ItemInfoObservation(13463, _latestAt, "Dreamfoil", 1));
}
