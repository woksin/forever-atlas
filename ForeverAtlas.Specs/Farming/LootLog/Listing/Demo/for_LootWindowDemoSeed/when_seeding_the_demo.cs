using ForeverAtlas.Farming.LootLog;
using ForeverAtlas.Farming.LootLog.Listing;
using ForeverAtlas.Farming.LootLog.Listing.Demo;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Specs.Farming.LootLog.Listing.Demo.for_LootWindowDemoSeed;

public class when_seeding_the_demo : a_demo_seed_context
{
    EventForEventSourceId[] _events = [];

    async Task Because() => _events = [.. await new LootWindowDemoSeed().Seed(context)];

    [Fact] public void should_sit_after_the_sample_sessions_and_before_the_auction_history() =>
        new LootWindowDemoSeed().Position.ShouldEqual(550);

    [Fact] public void should_observe_the_window_then_index_it_on_the_workspace() =>
        _events.Select(entry => entry.Event.GetType()).ShouldEqual([typeof(LootWindowObserved), typeof(WorkspaceLootWindowsIndexed)]);

    [Fact] public void should_observe_the_window_on_its_deterministic_loot_window_id() =>
        _events[0].EventSourceId.ToString().ShouldEqual(LootWindowId.For(workspace, "sample-loot-1").ToString());

    [Fact] public void should_index_the_window_on_the_workspace() =>
        _events[1].EventSourceId.ToString().ShouldEqual(workspace.ToString());

    [Fact] public void should_keep_the_sample_window_scalars() =>
        Observation().RecordId.ShouldEqual("sample-loot-1");

    [Fact] public void should_observe_the_window_a_day_before_the_export() =>
        Observation().ObservedAt.ShouldEqual(export.ExportedAt.AddDays(-1));

    [Fact] public void should_keep_the_sample_creature() =>
        (Observation().Sources[0].SourceType, Observation().Sources[0].SourceId, Observation().Sources[0].SourceName)
            .ShouldEqual(("Creature", (int?)9952014, (string?)"Sample Hall Steward"));

    [Fact] public void should_keep_the_sample_items_in_order() =>
        Observation().Sources[0].Items.Select(item => (item.ItemId, item.Quantity)).ShouldEqual(new[] { (900001, 4), (900002, 2) });

    [Fact] public void should_take_provenance_from_the_demo_import() =>
        ((LootWindowObserved)_events[0].Event).Provenance.ShouldEqual(
            new LootLogProvenance(context.Batch, export.Source.Id, export.Source.Version, export.Game.Build));

    LootWindowObservation Observation() => ((LootWindowObserved)_events[0].Event).Observation;
}
