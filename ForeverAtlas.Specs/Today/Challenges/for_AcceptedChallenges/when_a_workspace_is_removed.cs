using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Chronicle.Testing;
using Cratis.Chronicle.Testing.EventSequences;
using ForeverAtlas.Today.Challenges;
using ForeverAtlas.Today.Challenges.Accepting;
using ForeverAtlas.Today.Challenges.Progress;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Creation;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Specs.Today.Challenges.for_AcceptedChallenges;

public class when_a_workspace_is_removed : Specification
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task should_drop_its_owned_challenges_without_affecting_another_workspace(bool legacyRemoval)
    {
        using var scenario = new EventScenario();
        var workspace = WorkspaceId.New();
        var other = WorkspaceId.New();
        foreach (var owner in new[] { workspace, other })
            await scenario.Given.ForEventSource(owner).Events(new WorkspaceCreated(new("Test"), false),
                new WeeklyChallengeAccepted(owner, new(Guid.NewGuid()), new("2026-03-02"), new(ChallengeKind.Goals), 1, null, null));
        (await scenario.ReadModels.GetInstanceById<AcceptedChallenges>(workspace.Value))!.Entries.Length.ShouldEqual(1);

        await scenario.Given.ForEventSource(workspace).Events(legacyRemoval ? new WorkspaceItemRemoved() : (object)new WorkspaceDeleted());

        (await scenario.ReadModels.GetInstanceById<AcceptedChallenges>(workspace.Value)).ShouldBeNull();
        (await scenario.ReadModels.GetInstanceById<AcceptedChallenges>(other.Value))!.Entries.Length.ShouldEqual(1);
    }
}
