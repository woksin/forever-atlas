using ForeverAtlas.Inventory.Restock.Substitutions.Saving;
using ForeverAtlas.Inventory.Restock.Substitutions.Saving.Demo;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;

namespace ForeverAtlas.Specs.Inventory.Restock.Substitutions.Saving.Demo.for_ConsumableGroupDemoSeed;

public class when_another_workspace_exists : a_demo_seed_context
{
    EventForEventSourceId[] _events = [];

    async Task Because() => _events = [.. await new ConsumableGroupDemoSeed().Seed(context)];

    [Fact] public void should_not_target_the_other_workspace_or_its_characters() =>
        _events.Select(entry => entry.EventSourceId.ToString()).Intersect(otherContext.Characters.Values.Select(character => character.ToString())
            .Append(otherWorkspace.ToString())).ShouldBeEmpty();

    [Fact] public void should_not_reuse_the_group_id_the_other_workspace_would_derive() =>
        ((ConsumableGroupSaved)_events.Single().Event).Group.Id.Value.ShouldNotEqual(otherContext.IdFor("consumable-group", "sample-recovery-supplies"));
}
