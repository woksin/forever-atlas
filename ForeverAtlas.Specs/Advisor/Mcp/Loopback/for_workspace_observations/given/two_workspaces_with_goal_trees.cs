using ForeverAtlas.Collections.Goals.Progress;
using ForeverAtlas.Goals.Tree;
using ForeverAtlas.Professions.Matrix.Records;

namespace ForeverAtlas.Specs.Advisor.Mcp.Loopback.for_workspace_observations.given;

public abstract class two_workspaces_with_goal_trees : two_workspaces
{
    protected readonly AccountGoalId _ownAccountGoal = new(Guid.NewGuid());

    void Establish()
    {
        var target = new GoalTarget(GoalMeasure.Level, Amount: 70);
        Rows(
            new GoalTree(_foreign, [new(Guid.NewGuid(), "Foreign level goal", target, [_foreignCharacter], null, null, [], _observedAt, null)], false),
            new GoalTree(_granted, [new(_ownAccountGoal, "Local level goal", target, [_ownCharacter, _foreignCharacter], null, null, [], _observedAt, null)], false));
        Rows<CharacterProfessionRecords>();
        Rows<CollectionGoalBook>();
    }
}
