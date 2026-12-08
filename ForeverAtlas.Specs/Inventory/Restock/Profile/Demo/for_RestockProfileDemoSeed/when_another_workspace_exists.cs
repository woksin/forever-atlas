using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Inventory.Restock;
using ForeverAtlas.Inventory.Restock.Profile;
using ForeverAtlas.Inventory.Restock.Profile.Demo;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;

namespace ForeverAtlas.Specs.Inventory.Restock.Profile.Demo.for_RestockProfileDemoSeed;

public class when_another_workspace_exists : a_demo_seed_context
{
    EventForEventSourceId[] _events = [];

    async Task Because() => _events = [.. await new RestockProfileDemoSeed().Seed(context)];

    [Fact] public void should_not_target_the_other_workspace_its_profiles_or_its_characters() =>
        _events.Select(entry => entry.EventSourceId.ToString()).Intersect(otherContext.Characters.Values.Select(character => character.ToString())
            .Append(otherWorkspace.ToString())
            .Concat(otherContext.Characters.Values.Select(character => RestockProfileId.For(otherWorkspace, character).ToString()))).ShouldBeEmpty();

    [Fact] public void should_not_save_a_profile_for_a_character_of_the_other_workspace() =>
        otherContext.Characters.Values.Contains(((RestockProfileSaved)_events.Single().Event).CharacterId).ShouldBeFalse();
}
