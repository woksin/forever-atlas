using ForeverAtlas.Advisor.Tools.WorkspaceReads;

namespace ForeverAtlas.Specs.Advisor.Mcp.Loopback.for_workspace_observations;

public class when_reading_account_goal_tree : given.two_workspaces_with_goal_trees
{
    ObservationPage<AccountGoalObservation> _result = null!;

    async Task Because() => _result = await Call(tools => tools.GoalTree(default));

    [Fact]
    public void should_only_return_the_granted_workspace_goal() =>
        _result.UntrustedObservations.Single().GoalId.ShouldEqual(_ownAccountGoal.Value);

    [Fact]
    public void should_only_resolve_owners_from_the_granted_workspace() =>
        _result.UntrustedObservations.Single().Owners.Single().CharacterId.ShouldEqual(_ownCharacter.Value);

    [Fact]
    public void should_leave_the_foreign_owner_progress_unknown() =>
        _result.UntrustedObservations.Single().UnknownOwners.ShouldEqual(1);

    [Fact]
    public void should_only_identify_granted_workspace_characters_in_next_steps() =>
        _result.UntrustedObservations.Single().NextSteps.Single(step => step.Character is not null)
            .Character!.CharacterId.ShouldEqual(_ownCharacter.Value);
}
