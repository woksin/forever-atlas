using ForeverAtlas.Goals.Milestones;
using ForeverAtlas.Goals.Milestones.Observing;
using ForeverAtlas.Goals.Tree;
using ForeverAtlas.Goals.Tree.Completing;
using ForeverAtlas.Goals.Tree.Defining;
using ForeverAtlas.Workspaces;
using static ForeverAtlas.Accounts.Import.DemoAccountFixture;

namespace ForeverAtlas.Accounts.Import.Demo;

internal static class DemoGoals
{
    internal static IEnumerable<EventForEventSourceId> Events(WorkspaceId workspace, DateTimeOffset now)
    {
        var tailor = CharacterId.For(workspace, Alias, Aster);
        AccountGoalId expedition = Guid.NewGuid();
        AccountGoalId level = Guid.NewGuid();
        AccountGoalId fieldMap = Guid.NewGuid();
        AccountGoalId packKit = Guid.NewGuid();
        AccountGoalId deliverKit = Guid.NewGuid();

        yield return new(workspace, new AccountGoalDefined(expedition, "Sample archive expedition", GoalTarget.Manual, [], null, null, []));
        yield return new(workspace, new AccountGoalDefined(level, "Sample: reach level 35", new(GoalMeasure.Level, Amount: 35),
            [tailor], null, expedition, []));
        yield return new(workspace, new AccountGoalDefined(fieldMap, "Sample: review the field map", GoalTarget.Manual, [], null, expedition, []));
        yield return new(workspace, new AccountGoalDefined(packKit, "Sample: pack the field kit", GoalTarget.Manual, [], null, expedition, []));
        yield return new(workspace, new AccountGoalDefined(deliverKit, "Sample: deliver the field kit", GoalTarget.Manual, [], now.AddDays(7),
            expedition, [packKit]));
        yield return new(workspace, new GoalReachedObserved(GoalKind.Account, level.Value));
        yield return new(workspace, new AccountGoalCompletionMarked(fieldMap, true));
    }
}
