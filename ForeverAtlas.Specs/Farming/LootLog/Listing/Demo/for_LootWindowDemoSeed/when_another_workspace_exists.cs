using ForeverAtlas.Farming.LootLog;
using ForeverAtlas.Farming.LootLog.Listing;
using ForeverAtlas.Farming.LootLog.Listing.Demo;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;

namespace ForeverAtlas.Specs.Farming.LootLog.Listing.Demo.for_LootWindowDemoSeed;

public class when_another_workspace_exists : a_demo_seed_context
{
    EventForEventSourceId[] _events = [];

    async Task Because() => _events = [.. await new LootWindowDemoSeed().Seed(context)];

    [Fact] public void should_not_target_the_other_workspace_or_its_loot_window() =>
        _events.Select(entry => entry.EventSourceId.ToString()).Intersect(
            [otherWorkspace.ToString(), LootWindowId.For(otherWorkspace, "sample-loot-1").ToString()]).ShouldBeEmpty();

    [Fact] public void should_not_record_the_other_workspaces_import_batch() =>
        _events.Select(entry => entry.Event).OfType<LootWindowObserved>()
            .Any(fact => fact.WorkspaceId == otherWorkspace || fact.Provenance.BatchId == otherContext.Batch).ShouldBeFalse();
}
