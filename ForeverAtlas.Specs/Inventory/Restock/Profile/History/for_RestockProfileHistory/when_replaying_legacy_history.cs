using Cratis.Chronicle.Events;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Inventory.Restock;
using ForeverAtlas.Inventory.Restock.Profile;
using ForeverAtlas.Inventory.Restock.Profile.History;
using ForeverAtlas.Inventory.Restock.Undoing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.Journal;

namespace ForeverAtlas.Specs.Inventory.Restock.Profile.History.for_RestockProfileHistory;

public class when_replaying_legacy_history
{
    static readonly WorkspaceId workspace = WorkspaceId.New();
    static readonly CharacterId character = CharacterId.New();
    static readonly RestockProfileId stream = RestockProfileId.For(workspace, character);

    static EventContext At(long sequence) => EventContext.EmptyWithEventSourceId(stream) with
    {
        Occurred = DateTimeOffset.UnixEpoch.AddMinutes(sequence),
        SequenceNumber = (ulong)sequence
    };

    static RestockTarget[] Targets(int quantity) => [new(2589, "Linen Cloth", quantity, null)];

    // The stored events of one profile: `saves` saves (the last repeats its targets), then the undo of the newest save.
    static (StreamChanges Legacy, RestockProfileHistory History) Replay(int saves)
    {
        StreamChanges? legacy = null;
        RestockProfileHistory? history = null;
        for (var index = 1; index <= saves; index++)
        {
            var saved = new RestockProfileSaved(workspace, character, Targets(Math.Min(index, saves - 1)));
            legacy = StreamChanges.Reduce(saved, legacy, At(index));
            history = RestockProfileHistory.Reduce(saved, history, At(index));
        }

        var before = history!.Find(saves)!.Before;
        var undone = new RestockProfileSaveUndone(workspace, character, before?.Items ?? [], before?.SavedAt);
        legacy = StreamChanges.Reduce(undone, legacy, At(saves + 1));
        history = RestockProfileHistory.Reduce(undone, history, At(saves + 1));
        legacy = StreamChanges.Reduce(new StreamChangeUndone(saves), legacy);
        history = RestockProfileHistory.Reduce(new StreamChangeUndone(saves), history, At(saves + 2));
        return (legacy!, history!);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(12)]
    public void should_hold_the_entries_the_legacy_journal_holds_for_the_same_events(int saves)
    {
        var (legacy, history) = Replay(saves);

        history.Entries.Length.ShouldEqual(legacy.Entries.Length);
        for (var index = 0; index < legacy.Entries.Length; index++)
        {
            var expected = legacy.Entries[index];
            var actual = history.Entries[index];
            actual.Id.ShouldEqual(expected.Id);
            actual.At.ShouldEqual(expected.At);
            RestockProfileChangeSource.LegacyKindOf(actual.Change).ShouldEqual(expected.Kind);
            actual.CharacterId.ShouldEqual(expected.OwnerId);
            (actual.Before?.SavedAt).ShouldEqual(expected.Prior.Restock?.SavedAt);
            (actual.Before?.Items ?? []).SequenceEqual(expected.Prior.Restock?.Items ?? []).ShouldBeTrue();
            actual.Undone.ShouldEqual(expected.Undone);
            actual.UndoOf.ShouldEqual(expected.UndoOf);
        }

        (history.Current?.SavedAt).ShouldEqual(legacy.State.Restock?.SavedAt);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(12)]
    public void should_list_each_legacy_row_once_under_its_legacy_kind(int saves)
    {
        var (legacy, history) = Replay(saves);

        var rows = history.ToChanges().ToArray();

        rows.Select(row => (row.Id, row.LegacyKind)).SequenceEqual(legacy.Entries.Select(entry => (entry.Id, (RecentChangeKind?)entry.Kind))).ShouldBeTrue();
        rows.All(row => row.StreamId.Value == stream.Value && row.OwnerId == character && row.Label is null && row.ItemId is null &&
            row.Workspace == workspace).ShouldBeTrue();
    }

    [Fact]
    public void should_offer_no_undo_for_the_undone_save_or_the_put_back_its_undo_made()
    {
        var (_, history) = Replay(3);
        var now = DateTimeOffset.UnixEpoch.AddMinutes(10);

        var availability = history.ToChanges().ToDictionary(row => row.Id, row => row.AvailabilityAt(now));

        availability[3].ShouldEqual(UndoAvailability.Undone);
        availability[4].ShouldEqual(UndoAvailability.NotSupported);
    }

    [Theory]
    [InlineData(1L, 9L)] // A change this history does not hold.
    [InlineData(2L, 9L)] // An own change whose compensation is not the entry just before the marker.
    public void should_tag_no_entry_as_an_undo_when_none_sits_just_before_the_marker(long changeId, long markerSequence)
    {
        var first = RestockProfileHistory.Reduce(new RestockProfileSaved(workspace, character, Targets(5)), null, At(2));
        var history = RestockProfileHistory.Reduce(new RestockProfileSaved(workspace, character, Targets(8)), first, At(3));

        var after = RestockProfileHistory.Reduce(new StreamChangeUndone(changeId), history, At(markerSequence))!;

        after.Entries.Any(entry => entry.UndoOf is not null).ShouldBeFalse();
        after.Entries.Where(entry => entry.Undone).Select(entry => entry.Id)
            .SequenceEqual(history.Entries.Where(entry => entry.Id == changeId).Select(entry => entry.Id)).ShouldBeTrue();
    }
}
