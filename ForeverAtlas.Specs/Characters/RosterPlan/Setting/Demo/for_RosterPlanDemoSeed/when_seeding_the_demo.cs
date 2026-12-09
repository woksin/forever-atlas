using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Roles;
using ForeverAtlas.Characters.RosterPlan.Setting;
using ForeverAtlas.Characters.RosterPlan.Setting.Demo;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;

namespace ForeverAtlas.Specs.Characters.RosterPlan.Setting.Demo.for_RosterPlanDemoSeed;

public class when_seeding_the_demo : a_demo_seed_context
{
    EventForEventSourceId[] _events = [];

    async Task Because() => _events = [.. await new RosterPlanDemoSeed().Seed(context)];

    [Fact] public void should_sit_at_position_900() => new RosterPlanDemoSeed().Position.ShouldEqual(900);

    [Fact] public void should_set_the_tailors_plan_then_the_couriers() =>
        _events.Select(entry => $"{entry.EventSourceId}|{Plan(entry).WorkspaceId}|{string.Join(',', Plan(entry).Plan.Professions)}|" +
            $"{string.Join(',', Plan(entry).Plan.SecondarySkills)}|{string.Join(',', Plan(entry).Plan.Roles)}")
            .ShouldEqual(new[]
            {
                $"{context.Character(DemoAccountFixture.Aster)}|{context.Workspace}|alchemy|cooking,first aid|{CharacterRole.Main},{CharacterRole.Crafter}",
                $"{context.Character(DemoAccountFixture.Ember)}|{context.Workspace}|tailoring||{CharacterRole.Crafter}"
            });

    static RosterPlanSet Plan(EventForEventSourceId entry) => (RosterPlanSet)entry.Event;
}
