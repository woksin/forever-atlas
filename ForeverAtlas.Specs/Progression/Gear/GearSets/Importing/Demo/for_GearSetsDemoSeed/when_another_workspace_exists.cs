using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Gear.GearSets.Importing;
using ForeverAtlas.Progression.Gear.GearSets.Importing.Demo;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;

namespace ForeverAtlas.Specs.Progression.Gear.GearSets.Importing.Demo.for_GearSetsDemoSeed;

public class when_another_workspace_exists : a_demo_seed_context
{
    EventForEventSourceId[] _events = [];

    async Task Because() => _events = [.. await new GearSetsDemoSeed().Seed(context)];

    [Fact] public void should_not_target_the_other_workspace_or_its_characters() =>
        _events.Select(entry => entry.EventSourceId.ToString()).Intersect(otherContext.Characters.Values.Select(character => character.ToString())
            .Append(otherWorkspace.ToString())).ShouldBeEmpty();

    [Fact] public void should_not_name_the_other_workspace() =>
        _events.Select(entry => ((GearSetsObserved)entry.Event).WorkspaceId).Contains(otherWorkspace).ShouldBeFalse();
}
