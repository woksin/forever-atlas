using ForeverAtlas.Farming.Sessions.Sampling.Demo;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;

namespace ForeverAtlas.Specs.Farming.Sessions.Sampling.Demo.for_SampleFarmSessionsDemoSeed;

public class when_another_workspace_exists : a_demo_seed_context
{
    EventForEventSourceId[] _events = [];
    EventForEventSourceId[] _otherEvents = [];

    async Task Because()
    {
        _events = [.. await new SampleFarmSessionsDemoSeed().Seed(context)];
        _otherEvents = [.. await new SampleFarmSessionsDemoSeed().Seed(otherContext)];
    }

    [Fact] public void should_not_share_any_target_with_the_other_workspaces_seed() =>
        _events.Select(entry => entry.EventSourceId.ToString()).Intersect(_otherEvents.Select(entry => entry.EventSourceId.ToString())).ShouldBeEmpty();

    [Fact] public void should_not_target_the_other_workspace_or_its_characters() =>
        _events.Select(entry => entry.EventSourceId.ToString()).Intersect(otherContext.Characters.Values.Select(character => character.ToString())
            .Append(otherWorkspace.ToString())).ShouldBeEmpty();
}
