using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Goals.Gold.Progress;
using ForeverAtlas.Goals.Gold.Setting;
using ForeverAtlas.Goals.Milestones;
using ForeverAtlas.Goals.Milestones.Observing;
using ForeverAtlas.Goals.Tree;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Specs.Goals.Milestones;

public class when_recording_goals_in_a_workspace : Specification
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void should_assign_a_gold_goal_only_in_the_characters_workspace(bool ownsCharacter)
    {
        var character = CharacterId.New();
        var owner = new WorkspaceContents(WorkspaceId.New(), false, [character.Value], []);
        var scope = ownsCharacter ? owner : new WorkspaceContents(WorkspaceId.New(), false, [], []);
        var command = new SetGoldGoal(scope.Id, new(Guid.NewGuid()), new GoldGoalName("Mount"), new Copper(1_000), character, null, new(7), null);

        command.Handle(null, scope).TryGetResult(out _).ShouldEqual(ownsCharacter);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void should_record_an_account_milestone_only_in_the_goals_workspace(bool ownsGoal)
    {
        var goal = new AccountGoal(new(Guid.NewGuid()), "Train", GoalTarget.Manual, [], null, null, [], DateTimeOffset.UnixEpoch, null);
        var owner = new GoalTree(WorkspaceId.New(), [goal], false);
        var tree = ownsGoal ? owner : new GoalTree(WorkspaceId.New(), [], false);
        var scope = new WorkspaceContents(tree.Id, false, [], []);
        var command = new RecordGoalsReached(scope.Id, GoalKind.Account, [new(goal.Id.Value)]);

        command.Handle(null, scope, tree, null).TryGetResult(out _).ShouldEqual(ownsGoal);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void should_record_a_gold_milestone_only_in_the_goals_workspace(bool ownsGoal)
    {
        var goal = new GoldGoal(new(Guid.NewGuid()), "Mount", 1_000, null, null, 7, null, DateTimeOffset.UnixEpoch);
        var owner = new GoldGoalBook(WorkspaceId.New(), [goal], false);
        var book = ownsGoal ? owner : new GoldGoalBook(WorkspaceId.New(), [], false);
        var scope = new WorkspaceContents(book.Id, false, [], []);
        var command = new RecordGoalsReached(scope.Id, GoalKind.Gold, [new(goal.Id.Value)]);

        command.Handle(null, scope, null, book).TryGetResult(out _).ShouldEqual(ownsGoal);
    }
}
