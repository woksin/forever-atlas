using Cratis.Chronicle.Events;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Leveling;
using ForeverAtlas.Progression.Leveling.History;
using ForeverAtlas.Progression.Leveling.TargetSetting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes.Journal;

namespace ForeverAtlas.Specs.Progression.Leveling.History.for_LevelingTargetHistory;

public class when_another_slice_undo_marker_follows
{
    [Fact]
    public void should_leave_every_entry_as_it_was()
    {
        var workspace = WorkspaceId.New();
        EventContext At(ulong sequence) => EventContext.EmptyWithEventSourceId(workspace) with { Occurred = DateTimeOffset.UnixEpoch, SequenceNumber = sequence };
        var history = LevelingTargetHistory.Reduce(new LevelingTargetSet(workspace, new(new CharacterId(Guid.NewGuid()), 14, "2031-06-01")), null, At(3));

        var after = LevelingTargetHistory.Reduce(new StreamChangeUndone(1), history, At(9))!;

        after.Entries.SequenceEqual(history.Entries).ShouldBeTrue();
    }
}
