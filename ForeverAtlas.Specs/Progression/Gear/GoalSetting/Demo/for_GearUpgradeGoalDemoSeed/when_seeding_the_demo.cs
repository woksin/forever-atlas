using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Gear.GoalSetting;
using ForeverAtlas.Progression.Gear.GoalSetting.Demo;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;

namespace ForeverAtlas.Specs.Progression.Gear.GoalSetting.Demo.for_GearUpgradeGoalDemoSeed;

public class when_seeding_the_demo : a_demo_seed_context
{
    EventForEventSourceId[] _events = [];

    async Task Because() => _events = [.. await new GearUpgradeGoalDemoSeed().Seed(context)];

    [Fact] public void should_sit_after_the_reputation_goal() => new GearUpgradeGoalDemoSeed().Position.ShouldEqual(270);

    [Fact] public void should_set_the_tailors_upgrade_goal() =>
        $"{_events.Single().EventSourceId}|{((GearUpgradeGoalSet)_events.Single().Event).Slot}|{((GearUpgradeGoalSet)_events.Single().Event).Item.Value}|{((GearUpgradeGoalSet)_events.Single().Event).PathKey}"
            .ShouldEqual($"{context.Character(DemoAccountFixture.Aster)}|1|9900001|recipe:9900001");
}
