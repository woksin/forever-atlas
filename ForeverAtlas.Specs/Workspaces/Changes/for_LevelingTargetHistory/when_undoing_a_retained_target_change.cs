using Cratis.Chronicle.Events;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Leveling;
using ForeverAtlas.Progression.Leveling.History;
using ForeverAtlas.Progression.Leveling.TargetClearing;
using ForeverAtlas.Progression.Leveling.TargetSetting;
using ForeverAtlas.Progression.Leveling.Targets;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.Undoing;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Specs.Workspaces.Changes.for_LevelingTargetHistory;

public class when_undoing_a_retained_target_change
{
    [Theory]
    [InlineData(null, 40, false)]
    [InlineData(39, 40, false)]
    [InlineData(39, null, false)]
    [InlineData(39, null, true)]
    public void should_keep_the_original_row_and_only_compensate_the_state_it_left(int? before, int? after, bool intervening)
    {
        var workspace = WorkspaceId.New();
        var character = new CharacterId(Guid.NewGuid());
        var context = EventContext.EmptyWithEventSourceId(workspace) with { Occurred = DateTimeOffset.UnixEpoch };
        StoredLevelingTarget Target(int level) => new(character, level, "2031-06-01");
        var journal = before is { } oldLevel
            ? LevelingTargetHistory.Reduce(new LevelingTargetSet(workspace, Target(oldLevel)), null, context with { SequenceNumber = 7UL })
            : null;
        journal = after is { } newLevel
            ? LevelingTargetHistory.Reduce(new LevelingTargetSet(workspace, Target(newLevel)), journal, context with { SequenceNumber = 8UL })
            : LevelingTargetHistory.Reduce(new LevelingTargetCleared(workspace, character), journal, context with { SequenceNumber = 8UL });
        var row = journal.Entries.Last();
        journal.Id.Value.ShouldEqual(workspace.Value);
        row.Id.ShouldEqual(8L);
        row.CharacterId.ShouldEqual(character);
        journal.ToChanges().Last().LegacyKind.ShouldEqual(after is null ? RecentChangeKind.LevelingTargetCleared : RecentChangeKind.LevelingTargetSet);

        var book = intervening ? new LevelingTargetBook(workspace, [Target(43).ToTarget()]) : journal.Book;
        var (compensation, refusal) = LevelingTargetUndo.Decide(workspace, row.ToChange(), book);
        if (intervening)
        {
            compensation.ShouldBeNull();
            refusal.ShouldEqual(UndoProblem.StateChanged);
        }
        else
        {
            refusal.ShouldBeNull();
            object expected = before is { } level ? new LevelingTargetSet(workspace, Target(level)) : new LevelingTargetCleared(workspace, character);
            compensation.ShouldEqual(expected);
        }

        LevelingTargetHistory.Reduce(new WorkspaceDeleted(), journal).ShouldBeNull();
    }
}
