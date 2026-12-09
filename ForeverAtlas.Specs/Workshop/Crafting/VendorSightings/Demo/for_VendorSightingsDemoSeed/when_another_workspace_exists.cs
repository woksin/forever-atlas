using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;
using ForeverAtlas.Workshop.Crafting.VendorSightings;
using ForeverAtlas.Workshop.Crafting.VendorSightings.Demo;

namespace ForeverAtlas.Specs.Workshop.Crafting.VendorSightings.Demo.for_VendorSightingsDemoSeed;

public class when_another_workspace_exists : a_demo_seed_context
{
    EventForEventSourceId[] _events = [];

    async Task Because() => _events = [.. await new VendorSightingsDemoSeed().Seed(context)];

    [Fact] public void should_not_target_the_other_workspace_or_its_characters() =>
        _events.Select(entry => entry.EventSourceId.ToString()).Intersect(otherContext.Characters.Values.Select(character => character.ToString())
            .Append(otherWorkspace.ToString())).ShouldBeEmpty();

    [Fact] public void should_not_record_sightings_for_the_other_workspace_or_its_import() =>
        _events.Select(entry => (RecipeVendorSightingsObserved)entry.Event)
            .Any(sighting => sighting.WorkspaceId == otherWorkspace || sighting.ImportBatchId == otherContext.Batch).ShouldBeFalse();
}
