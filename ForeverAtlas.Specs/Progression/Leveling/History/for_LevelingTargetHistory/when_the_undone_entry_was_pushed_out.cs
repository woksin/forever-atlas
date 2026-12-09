using Cratis.Chronicle.Events;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Leveling;
using ForeverAtlas.Progression.Leveling.History;
using ForeverAtlas.Progression.Leveling.TargetSetting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes.Journal;

namespace ForeverAtlas.Specs.Progression.Leveling.History.for_LevelingTargetHistory;

public class when_the_undone_entry_was_pushed_out
{
    [Fact]
    public void should_still_mark_the_compensation_as_the_undo_of_it()
    {
        var workspace = WorkspaceId.New();
        var character = new CharacterId(Guid.NewGuid());
        EventContext At(ulong sequence) => EventContext.EmptyWithEventSourceId(workspace) with { Occurred = DateTimeOffset.UnixEpoch, SequenceNumber = sequence };
        LevelingTargetHistory? history = null;
        for (var index = 0; index < LevelingTargetHistory.MaximumEntries + 1; index++)
            history = LevelingTargetHistory.Reduce(new LevelingTargetSet(workspace, new(character, 10 + index, "2031-06-01")), history, At((ulong)(10 + index)));

        // The compensation is the newest entry, and the entry it undoes is no longer retained.
        var undone = LevelingTargetHistory.Reduce(new StreamChangeUndone(5), history, At(21))!;

        undone.Entries.Length.ShouldEqual(LevelingTargetHistory.MaximumEntries);
        undone.Entries.Count(entry => entry.Undone).ShouldEqual(0);
        undone.Entries.Single(entry => entry.UndoOf == 5).Id.ShouldEqual(20L);
    }
}
