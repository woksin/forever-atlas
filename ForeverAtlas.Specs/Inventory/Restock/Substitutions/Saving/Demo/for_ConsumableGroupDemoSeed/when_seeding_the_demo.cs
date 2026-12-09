using ForeverAtlas.Inventory.Restock.Substitutions.Saving;
using ForeverAtlas.Inventory.Restock.Substitutions.Saving.Demo;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;

namespace ForeverAtlas.Specs.Inventory.Restock.Substitutions.Saving.Demo.for_ConsumableGroupDemoSeed;

public class when_seeding_the_demo : a_demo_seed_context
{
    EventForEventSourceId[] _events = [];

    async Task Because() => _events = [.. await new ConsumableGroupDemoSeed().Seed(context)];

    [Fact] public void should_follow_the_restock_profile() =>
        new ConsumableGroupDemoSeed().Position.ShouldEqual(130);

    [Fact] public void should_save_on_the_workspace_stream() =>
        _events.Select(entry => entry.EventSourceId.ToString()).ShouldEqual(new[] { workspace.ToString() });

    [Fact] public void should_group_the_two_recovery_consumables_on_a_derived_id() =>
        $"{Saved.WorkspaceId}|{Saved.Group.Id.Value}|{Saved.Group.Name}|{string.Join(",", Saved.Group.ItemIds)}"
            .ShouldEqual($"{workspace}|{context.IdFor("consumable-group", "sample-recovery-supplies")}|Sample recovery supplies|9951005,9951006");

    ConsumableGroupSaved Saved => (ConsumableGroupSaved)_events.Single().Event;
}
