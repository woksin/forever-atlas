using Cratis.Chronicle.Events;
using ForeverAtlas.Settings.SetupVault;
using ForeverAtlas.Settings.SetupVault.History;
using ForeverAtlas.Settings.SetupVault.Listing;
using ForeverAtlas.Settings.SetupVault.Removing;
using ForeverAtlas.Settings.SetupVault.Saving;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.Journal;

namespace ForeverAtlas.Specs.Settings.SetupVault.History.for_AddonSetupHistory;

public class when_replaying_legacy_history_with_an_undo
{
    [Fact]
    public void should_yield_the_rows_the_legacy_journal_yields_for_the_same_events()
    {
        var workspace = WorkspaceId.New();
        var raid = Guid.NewGuid();
        var dungeon = Guid.NewGuid();
        EventContext At(ulong sequence) => EventContext.EmptyWithEventSourceId(workspace) with { Occurred = DateTimeOffset.UnixEpoch, SequenceNumber = sequence };
        AddonSetupDetails Details(string name) => new(name, "DBM", null, null, "Main", null, null);

        StreamChanges? legacy = null;
        AddonSetupHistory? history = null;
        void Saved(ulong at, Guid entry, string name, ulong? previous)
        {
            var saved = new AddonSetupSaved(workspace, entry, Details(name), previous);
            legacy = StreamChanges.Reduce(saved, legacy, At(at));
            history = AddonSetupHistory.Reduce(saved, history, At(at));
        }

        void Restored(ulong at, Guid entry, string name, ulong? revision, ulong? previous)
        {
            var restored = new AddonSetupRestored(workspace, entry, Details(name), revision, previous);
            legacy = StreamChanges.Reduce(restored, legacy, At(at));
            history = AddonSetupHistory.Reduce(restored, history, At(at));
        }

        Saved(3, raid, "Raid", null);
        Saved(4, raid, "Raid two", 3);
        Saved(5, dungeon, "Dungeon", null);

        // A portable restore names no revision and is not a listed change.
        Restored(6, Guid.NewGuid(), "Imported", null, null);

        var removed = new AddonSetupRemoved(workspace, dungeon, "Dungeon", 5);
        legacy = StreamChanges.Reduce(removed, legacy, At(7));
        history = AddonSetupHistory.Reduce(removed, history, At(7));

        // The undo of the second save reinstates revision 3 and is followed by its marker.
        Restored(8, raid, "Raid", 3, 4);
        legacy = StreamChanges.Reduce(new StreamChangeUndone(4), legacy);
        history = AddonSetupHistory.Reduce(new StreamChangeUndone(4), history, At(9));

        var rows = history!.ToChanges().ToArray();
        rows.Length.ShouldEqual(legacy!.Entries.Length);
        for (var index = 0; index < legacy.Entries.Length; index++)
        {
            var expected = legacy.Entries[index];
            var actual = history.Entries[index];
            var row = rows[index];
            row.Id.ShouldEqual(expected.Id);
            row.LegacyKind.ShouldEqual((RecentChangeKind?)expected.Kind);
            row.Label.ShouldEqual(expected.Label);
            row.OwnerId.ShouldEqual(expected.OwnerId);
            row.Undone.ShouldEqual(expected.Undone);
            row.UndoOf.ShouldEqual(expected.UndoOf);
            row.Touches!.SequenceEqual(expected.Touches).ShouldBeTrue();
            row.AvailabilityAt(DateTimeOffset.UnixEpoch).ShouldEqual(legacy.AvailabilityOf(expected, DateTimeOffset.UnixEpoch));
            actual.EntryId.Value.ShouldEqual(expected.AddonSetup!.EntryId);
            actual.Before.ShouldEqual(expected.AddonSetup.Before);
            actual.After.ShouldEqual(expected.AddonSetup.After);
        }
    }
}
