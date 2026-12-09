using ForeverAtlas.Advisor.Tools.WorkspaceReads;

namespace ForeverAtlas.Specs.Advisor.Mcp.Loopback.for_workspace_observations;

public class when_reading_gold_goals : given.two_workspaces
{
    ObservationPage<GoldGoalObservation> _result = null!;

    async Task Because() => _result = await Call(tools => tools.GoldGoals(default));

    [Fact]
    public void should_return_only_the_granted_goal() => _result.UntrustedObservations.Single().GoalId.ShouldEqual(_ownGoal);
    [Fact]
    public void should_return_sanitized_goal_names_as_untrusted_data() => _result.UntrustedObservations.Single().Name.ShouldEqual(GoalName);
}
