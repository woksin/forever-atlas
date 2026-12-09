using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Reputation.GoalSetting;
using ForeverAtlas.Progression.Reputation.GoalSetting.Demo;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;

namespace ForeverAtlas.Specs.Progression.Reputation.GoalSetting.Demo.for_ReputationGoalDemoSeed;

public class when_seeding_the_demo : a_demo_seed_context
{
    EventForEventSourceId[] _events = [];

    async Task Because() => _events = [.. await new ReputationGoalDemoSeed().Seed(context)];

    [Fact] public void should_sit_after_the_collection_goals() => new ReputationGoalDemoSeed().Position.ShouldEqual(260);

    [Fact] public void should_set_the_tailors_honored_goal() =>
        $"{_events.Single().EventSourceId}|{((ReputationGoalSet)_events.Single().Event).Faction.Value}|{((ReputationGoalSet)_events.Single().Event).Target}"
            .ShouldEqual($"{context.Character(DemoAccountFixture.Aster)}|9920001|{ReputationStanding.Honored}");
}
