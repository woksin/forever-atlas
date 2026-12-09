using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Collections.Goals;
using ForeverAtlas.Collections.Goals.Setting;
using ForeverAtlas.Collections.Goals.Setting.Demo;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;

namespace ForeverAtlas.Specs.Collections.Goals.Setting.Demo.for_DemoCollectionGoalSeed;

public class when_seeding_the_demo : a_demo_seed_context
{
    EventForEventSourceId[] _events = [];

    async Task Because() => _events = [.. await new DemoCollectionGoalSeed().Seed(context)];

    [Fact] public void should_sit_after_the_gold_goal() => new DemoCollectionGoalSeed().Position.ShouldEqual(250);

    [Fact] public void should_set_both_goals_on_the_workspace() =>
        _events.Select(entry => entry.EventSourceId.ToString()).ShouldEqual(new[] { workspace.ToString(), workspace.ToString() });

    [Fact] public void should_set_the_mount_then_the_pet() =>
        _events.Select(entry => (CollectionGoalSet)entry.Event).Select(set => $"{set.Kind}|{set.CollectibleId.Value}|{set.BlockMinutes}|{set.SharedRun}")
            .ShouldEqual(new[] { $"{CollectionKind.Mount}|990001|25|", $"{CollectionKind.Pet}|990002|20|" });
}
