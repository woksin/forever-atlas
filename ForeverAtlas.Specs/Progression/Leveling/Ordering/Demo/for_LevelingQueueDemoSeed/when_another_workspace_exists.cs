using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Leveling.Ordering;
using ForeverAtlas.Progression.Leveling.Ordering.Demo;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;

namespace ForeverAtlas.Specs.Progression.Leveling.Ordering.Demo.for_LevelingQueueDemoSeed;

public class when_another_workspace_exists : a_demo_seed_context
{
    EventForEventSourceId[] _events = [];

    async Task Because() => _events = [.. await new LevelingQueueDemoSeed().Seed(context)];

    [Fact] public void should_not_target_the_other_workspace() =>
        _events.Select(entry => entry.EventSourceId.ToString()).ShouldNotContain(otherWorkspace.ToString());

    [Fact] public void should_not_queue_the_other_workspaces_characters() =>
        _events.SelectMany(entry => ((LevelingQueueOrderSet)entry.Event).CharacterIds).Intersect(otherContext.Characters.Values).ShouldBeEmpty();
}
