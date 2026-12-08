using Cratis.Chronicle.Events;
using ForeverAtlas.Settings.SetupVault;
using ForeverAtlas.Settings.SetupVault.History;
using ForeverAtlas.Settings.SetupVault.Listing;
using ForeverAtlas.Settings.SetupVault.Saving;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes.Journal;

namespace ForeverAtlas.Specs.Settings.SetupVault.History.for_AddonSetupHistory;

public class when_an_undo_marker_follows
{
    static readonly WorkspaceId workspace = WorkspaceId.New();
    static readonly Guid setup = Guid.NewGuid();

    static EventContext At(ulong sequence) => EventContext.EmptyWithEventSourceId(workspace) with { Occurred = DateTimeOffset.UnixEpoch, SequenceNumber = sequence };

    static AddonSetupDetails Details => new("Raid", "DBM", null, null, "Main", null, null);

    // Saves at 3 and 4, then the restore of revision 3 at 5.
    static AddonSetupHistory Seeded()
    {
        var history = AddonSetupHistory.Reduce(new AddonSetupSaved(workspace, setup, Details, null), null, At(3));
        history = AddonSetupHistory.Reduce(new AddonSetupSaved(workspace, setup, Details, 3), history, At(4));
        return AddonSetupHistory.Reduce(new AddonSetupRestored(workspace, setup, Details, 3, 4), history, At(5))!;
    }

    [Theory]
    // The marker right after the compensation: the change is undone and the compensation is its undo.
    [InlineData(4L, 6UL, 4L, 5L)]
    // Another slice's marker later on the stream: it names no entry here and none is beside it.
    [InlineData(1L, 9UL, null, null)]
    // A marker for this change that is not right after an entry: only the change is marked.
    [InlineData(4L, 9UL, 4L, null)]
    public void should_mark_only_the_named_change_and_the_entry_just_before_the_marker(long changeId, ulong marker, long? undone, long? compensation)
    {
        var after = AddonSetupHistory.Reduce(new StreamChangeUndone(changeId), Seeded(), At(marker))!;

        (after.Entries.SingleOrDefault(entry => entry.Undone)?.Id).ShouldEqual(undone);
        (after.Entries.SingleOrDefault(entry => entry.UndoOf is not null)?.Id).ShouldEqual(compensation);
    }

    [Fact]
    public void should_still_mark_the_compensation_when_the_undone_entry_was_pushed_out()
    {
        AddonSetupHistory? history = null;
        for (var index = 0; index < AddonSetupHistory.MaximumEntries + 1; index++)
            history = AddonSetupHistory.Reduce(new AddonSetupSaved(workspace, Guid.NewGuid(), Details, null), history, At((ulong)(10 + index)));

        var after = AddonSetupHistory.Reduce(new StreamChangeUndone(5), history, At(21))!;

        after.Entries.Length.ShouldEqual(AddonSetupHistory.MaximumEntries);
        after.Entries.Count(entry => entry.Undone).ShouldEqual(0);
        after.Entries.Single(entry => entry.UndoOf == 5).Id.ShouldEqual(20L);
    }
}
