using ModelContextProtocol;

namespace ForeverAtlas.Specs.Advisor.Mcp.Loopback.for_workspace_observations;

public class when_selecting_group_run_prep_outside_the_grant : given.group_runs
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task should_refuse_a_foreign_character_or_plan(bool selectForeignCharacter)
    {
        var character = selectForeignCharacter ? _foreignCharacter : _ownCharacter;
        Guid? plan = selectForeignCharacter ? null : _foreignPlan;
        var refusal = await Catch.Exception(() => Call(tools => tools.GroupRunPrep(character.Value, default, raidPlanId: plan)));

        refusal.ShouldBeOfExactType<McpException>();
    }
}
