using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Testing.Commands;
using ForeverAtlas.Agenda.WeekPlan;
using ForeverAtlas.Agenda.WeekPlan.Placing;
using ForeverAtlas.Goals.Tree;
using ForeverAtlas.Goals.Tree.Archiving;
using ForeverAtlas.Goals.Tree.Defining;
using ForeverAtlas.Goals.Tree.Linking;
using ForeverAtlas.Goals.Tree.Restoring;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Creation;

namespace ForeverAtlas.Specs.Agenda.WeekPlan.Placing;

public class when_placing_a_restored_subgoal : Specification
{
    readonly CommandScenario<PlaceWeekBlock> _scenario = new();
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly AccountGoalId _subgoal = new(Guid.NewGuid());
    CommandResult _result = null!;

    WeekBlockId BlockId => _result.ResponsePayload as WeekBlockId ?? WeekBlockId.NotSet;

    void Establish()
    {
        _scenario.PinGeneratedValue("id", WeekBlockId.New());
        AccountGoalId originalParent = new(Guid.NewGuid());
        AccountGoalId newParent = new(Guid.NewGuid());
        var target = GoalTarget.Manual;
        var definedAt = DateTimeOffset.UnixEpoch;

        _scenario.Given.ForEventSource(_workspace).Events(
            new WorkspaceCreated(new("Personal"), false),
            new AccountGoalDefined(originalParent, "Original parent", target, [], null, null, []),
            new AccountGoalDefined(newParent, "New parent", target, [], null, null, []),
            new AccountGoalDefined(_subgoal, "Subgoal", target, [], null, originalParent, []),
            new AccountGoalLinked(_subgoal, newParent, []),
            new AccountGoalArchived(newParent),
            new AccountGoalsRestored(newParent,
            [
                new(newParent, "New parent", target, [], null, null, [], definedAt, null, null, 0),
                new(_subgoal, "Subgoal", target, [], null, newParent, [], definedAt, null, null, 0)
            ], []),
            new AccountGoalArchived(originalParent));
    }

    async Task Because() => _result = await _scenario.Execute(new(
        _workspace, null, WeekBlockRules.Farm, "Farm", "2031-05-04", 0, 30, WeekBlockRules.GoalSchedule, _subgoal.Value));

    [Fact]
    public void should_accept_the_restored_subgoal_link() => _result.ShouldBeSuccessful();

    [Fact]
    public Task should_append_the_subgoal_link_to_the_generated_block() =>
        _scenario.ShouldHaveAppendedEvent<PlaceWeekBlock, WeekBlockPlaced>(BlockId,
            placed => placed.WorkspaceId == _workspace && placed.Source == WeekBlockRules.GoalSchedule && placed.SourceId == _subgoal.Value);

    [Fact]
    public Task should_index_the_generated_block_in_the_workspace() =>
        _scenario.ShouldHaveAppendedEvent<PlaceWeekBlock, WorkspaceWeekBlockIndexed>(_workspace, indexed => indexed.BlockId == BlockId.Value);

    async Task Destroy() => await _scenario.DisposeAsync();
}
