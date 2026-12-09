using Cratis.Arc.Commands;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Goals.Tree;
using ForeverAtlas.Goals.Tree.Editing;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Goals.Tree.Editing.for_EditAccountGoal;

public class when_an_edit_leaves_a_character_measure_without_owners : Specification
{
    [Theory]
    [InlineData(GoalMeasure.Level)]
    [InlineData(GoalMeasure.Reputation)]
    [InlineData(GoalMeasure.ProfessionSkill)]
    public async Task should_reject_the_edit(GoalMeasure measure)
    {
        var workspace = WorkspaceId.New();
        var goalId = new AccountGoalId(Guid.NewGuid());
        var goal = new AccountGoal(goalId, "Train", GoalTarget.Manual, [], null, null, [], DateTimeOffset.UnixEpoch, null);
        var target = new GoalTarget(measure, Amount: 40, FactionId: 1, Standing: ReputationStanding.Exalted, ProfessionKey: "Cooking");
        var command = new EditAccountGoal(workspace, goalId, target, [], null);

        var result = await command.DecideEdit(new(workspace, [goal], false), null, null,
            Substitute.For<ICommandPipeline>(), TestContext.Current.CancellationToken);

        (result.TryGetError(out var error) && error.Members.Contains(nameof(EditAccountGoal.Owners), StringComparer.OrdinalIgnoreCase)).ShouldBeTrue();
    }
}
