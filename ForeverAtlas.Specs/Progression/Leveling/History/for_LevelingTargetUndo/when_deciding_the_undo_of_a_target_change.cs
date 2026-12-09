using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Progression.Leveling;
using ForeverAtlas.Progression.Leveling.History;
using ForeverAtlas.Progression.Leveling.TargetClearing;
using ForeverAtlas.Progression.Leveling.TargetSetting;
using ForeverAtlas.Progression.Leveling.Targets;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes.Journal;
using ForeverAtlas.Workspaces.Changes.Undoing;

namespace ForeverAtlas.Specs.Progression.Leveling.History.for_LevelingTargetUndo;

public class when_deciding_the_undo_of_a_target_change
{
    static readonly WorkspaceId workspace = WorkspaceId.New();
    static readonly CharacterId character = new(Guid.NewGuid());

    static StoredLevelingTarget Target(int level) => new(character, level, "2031-06-01");

    static LevelingTargetBook Book(params StoredLevelingTarget[] targets) => new(workspace, [.. targets.Select(target => target.ToTarget())]);

    [Fact]
    public void should_restore_the_earlier_target_when_a_target_replaced_it()
    {
        var (compensation, problem) = LevelingTargetUndo.Decide(workspace, new(character, Target(14), Target(15)), Book(Target(15)));

        problem.ShouldBeNull();
        compensation.ShouldEqual(new LevelingTargetSet(workspace, Target(14)));
    }

    [Fact]
    public void should_clear_the_target_when_the_change_set_the_first_one()
    {
        var (compensation, problem) = LevelingTargetUndo.Decide(workspace, new(character, null, Target(15)), Book(Target(15)));

        problem.ShouldBeNull();
        compensation.ShouldEqual(new LevelingTargetCleared(workspace, character));
    }

    [Fact]
    public void should_set_the_target_back_when_the_change_cleared_it()
    {
        var (compensation, problem) = LevelingTargetUndo.Decide(workspace, new(character, Target(14), null), Book());

        problem.ShouldBeNull();
        compensation.ShouldEqual(new LevelingTargetSet(workspace, Target(14)));
    }

    [Fact]
    public void should_refuse_when_the_target_is_no_longer_where_the_change_left_it()
    {
        var (compensation, problem) = LevelingTargetUndo.Decide(workspace, new(character, Target(14), Target(15)), Book(Target(43)));

        compensation.ShouldBeNull();
        problem.ShouldEqual(UndoProblem.StateChanged);
    }

    [Fact]
    public void should_refuse_restoring_a_cleared_target_when_the_book_is_full()
    {
        var others = Enumerable.Range(0, LevelingTarget.MaximumTargets)
            .Select(index => new StoredLevelingTarget(new CharacterId(Guid.NewGuid()), 20 + index, "2031-06-01")).ToArray();

        var (compensation, problem) = LevelingTargetUndo.Decide(workspace, new(character, Target(14), null), Book(others));

        compensation.ShouldBeNull();
        problem.ShouldEqual(UndoProblem.StateChanged);
    }

    [Fact]
    public async Task should_refuse_when_the_character_is_gone()
    {
        var (compensation, problem) = await LevelingTargetUndo.Decide(
            workspace.Value, workspace, new(character, Target(14), Target(15)),
            _ => Task.FromResult<CharacterDetail?>(null), () => Task.FromResult<LevelingTargetBook?>(Book(Target(15))));

        compensation.ShouldBeNull();
        problem.ShouldEqual(UndoProblem.StateChanged);
    }
}
