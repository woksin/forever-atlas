using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Progression.Raids.Plans;
using ForeverAtlas.Progression.Raids.Readiness;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Progression.Raids.Readiness;

public class when_reading_a_raid_plan_with_a_character_outside_its_workspace : Specification
{
    [Fact]
    public async Task should_treat_the_character_as_missing()
    {
        var workspace = WorkspaceId.New();
        var now = DateTimeOffset.UnixEpoch;
        var character = new CharacterDetail(CharacterId.New(), WorkspaceId.New(), "Juniper", "Mage", "Human", 60, "Alliance", "EU", "PvE", now, false, []);
        var plan = new RaidPlan(new(Guid.NewGuid()), workspace, "test-raid", "Test raid", now.AddDays(1), null,
            [character.Id], false, null, null, now, [], [], "test-build", "test-catalog");
        var models = Substitute.For<IReadModels>();
        models.GetInstanceById<RaidPlan>(plan.Id.Value).Returns(Task.FromResult<RaidPlan?>(plan));
        models.GetInstanceById<CharacterDetail>(character.Id.Value).Returns(Task.FromResult<CharacterDetail?>(character));

        var result = await RaidReadiness.ReadinessForPlan(workspace, plan.Id, models, TimeProvider.System);

        var readiness = result!.Characters.Single();
        readiness.Found.ShouldBeFalse();
        readiness.Level.ShouldBeNull();
    }
}
