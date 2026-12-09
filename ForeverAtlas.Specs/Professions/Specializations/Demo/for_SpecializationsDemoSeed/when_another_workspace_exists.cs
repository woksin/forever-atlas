using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Professions.Specializations.Demo;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;

namespace ForeverAtlas.Specs.Professions.Specializations.Demo.for_SpecializationsDemoSeed;

public class when_another_workspace_exists : a_demo_seed_context
{
    EventForEventSourceId[] _events = [];

    async Task Because() => _events = [.. await new SpecializationsDemoSeed().Seed(context)];

    [Fact] public void should_not_target_streams_of_the_other_workspace() =>
        _events.Select(entry => entry.EventSourceId.ToString()).Intersect(
            DemoSpecializations.Events(otherWorkspace, otherContext.Character(DemoAccountFixture.Aster), otherContext.Batch, anchor.AddHours(-2))
                .Select(entry => entry.EventSourceId.ToString())).ShouldBeEmpty();
}
