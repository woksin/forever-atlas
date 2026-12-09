using Cratis.Chronicle.Events;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Leveling;
using ForeverAtlas.Progression.Leveling.History;
using ForeverAtlas.Progression.Leveling.TargetClearing;
using ForeverAtlas.Progression.Leveling.TargetSetting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes.Journal;

namespace ForeverAtlas.Specs.Progression.Leveling.History.for_LevelingTargetHistory;

public class when_replaying_legacy_history_with_an_undo
{
    [Fact]
    public void should_yield_the_rows_the_legacy_journal_yields_for_the_same_events()
    {
        var workspace = WorkspaceId.New();
        var character = new CharacterId(Guid.NewGuid());
        EventContext At(ulong sequence) => EventContext.EmptyWithEventSourceId(workspace) with { Occurred = DateTimeOffset.UnixEpoch, SequenceNumber = sequence };
        StoredLevelingTarget Target(int level) => new(character, level, "2031-06-01");

        var legacy = StreamChanges.Reduce(new LevelingTargetSet(workspace, Target(14)), null, At(3));
        var history = LevelingTargetHistory.Reduce(new LevelingTargetSet(workspace, Target(14)), null, At(3));
        legacy = StreamChanges.Reduce(new LevelingTargetSet(workspace, Target(15)), legacy, At(4));
        history = LevelingTargetHistory.Reduce(new LevelingTargetSet(workspace, Target(15)), history, At(4));
        legacy = StreamChanges.Reduce(new LevelingTargetSet(workspace, Target(14)), legacy, At(5));
        history = LevelingTargetHistory.Reduce(new LevelingTargetSet(workspace, Target(14)), history, At(5));
        legacy = StreamChanges.Reduce(new StreamChangeUndone(4), legacy)!;
        history = LevelingTargetHistory.Reduce(new StreamChangeUndone(4), history, At(6))!;

        history.Entries.Length.ShouldEqual(legacy.Entries.Length);
        for (var index = 0; index < legacy.Entries.Length; index++)
        {
            var expected = legacy.Entries[index];
            var actual = history.Entries[index];
            actual.Id.ShouldEqual(expected.Id);
            actual.CharacterId.ShouldEqual(expected.OwnerId!);
            actual.Before.ShouldEqual(expected.LevelingTarget!.Before);
            actual.After.ShouldEqual(expected.LevelingTarget.After);
            actual.Undone.ShouldEqual(expected.Undone);
            actual.UndoOf.ShouldEqual(expected.UndoOf);
        }
    }
}
