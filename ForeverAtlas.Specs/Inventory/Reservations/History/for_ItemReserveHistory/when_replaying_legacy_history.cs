using Cratis.Chronicle.Events;
using ForeverAtlas.Inventory.Reservations;
using ForeverAtlas.Inventory.Reservations.History;
using ForeverAtlas.Inventory.Reservations.Reserve;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.Journal;

namespace ForeverAtlas.Specs.Inventory.Reservations.History.for_ItemReserveHistory;

public class when_replaying_legacy_history
{
    const int Item = 2589;

    static readonly WorkspaceId workspace = WorkspaceId.New();
    static readonly ItemReserveId stream = ItemReserveId.For(workspace, Item);

    static EventContext At(long sequence) => EventContext.EmptyWithEventSourceId(stream) with
    {
        Occurred = DateTimeOffset.UnixEpoch.AddMinutes(sequence),
        SequenceNumber = (ulong)sequence
    };

    // The stored events of one reserve: `sets` changes, one set that changes nothing, then the undo of the newest change.
    static (StreamChanges Legacy, ItemReserveHistory History) Replay(int sets)
    {
        StreamChanges? legacy = null;
        ItemReserveHistory? history = null;
        void Set(long sequence, int quantity, string earmark)
        {
            var set = new ItemReserveSet(workspace, Item, quantity, earmark);
            legacy = StreamChanges.Reduce(set, legacy, At(sequence));
            history = ItemReserveHistory.Reduce(set, history, At(sequence));
        }

        for (var index = 1; index <= sets; index++) Set(index, index, "raid");
        Set(sets + 1, sets, "raid");
        Set(sets + 2, sets - 1, sets == 1 ? string.Empty : "raid");
        legacy = StreamChanges.Reduce(new StreamChangeUndone(sets), legacy);
        history = ItemReserveHistory.Reduce(new StreamChangeUndone(sets), history, At(sets + 3));
        return (legacy!, history!);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(12)]
    public void should_hold_the_entries_the_legacy_journal_holds_for_the_same_events(int sets)
    {
        var (legacy, history) = Replay(sets);

        history.Entries.Length.ShouldEqual(legacy.Entries.Length);
        for (var index = 0; index < legacy.Entries.Length; index++)
        {
            var expected = legacy.Entries[index];
            var actual = history.Entries[index];
            actual.Id.ShouldEqual(expected.Id);
            actual.At.ShouldEqual(expected.At);
            actual.ItemId.Value.ShouldEqual(expected.ItemId!.Value);
            (actual.Before?.Quantity.Value).ShouldEqual(expected.Prior.Reserve?.Quantity);
            (actual.Before?.Earmark.Value).ShouldEqual(expected.Prior.Reserve?.Earmark);
            actual.Undone.ShouldEqual(expected.Undone);
            actual.UndoOf.ShouldEqual(expected.UndoOf);
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(12)]
    public void should_list_each_legacy_row_once_under_its_legacy_kind(int sets)
    {
        var (legacy, history) = Replay(sets);

        var rows = history.ToChanges().ToArray();

        rows.Select(row => row.Id).SequenceEqual(legacy.Entries.Select(entry => entry.Id)).ShouldBeTrue();
        rows.All(row => row.LegacyKind == RecentChangeKind.ItemReserveSet && row.StreamId.Value == stream.Value &&
            row.OwnerId is null && row.Label is null && row.ItemId!.Value == Item && row.Workspace == workspace).ShouldBeTrue();
    }

    [Fact]
    public void should_offer_no_undo_for_the_undone_change_or_the_entry_its_undo_made()
    {
        var (_, history) = Replay(3);
        var now = DateTimeOffset.UnixEpoch.AddMinutes(10);

        var availability = history.ToChanges().ToDictionary(row => row.Id, row => row.AvailabilityAt(now));

        availability[3].ShouldEqual(UndoAvailability.Undone);
        availability[5].ShouldEqual(UndoAvailability.NotSupported);
    }

    [Theory]
    [InlineData(1L, 9L)] // A change this history does not hold.
    [InlineData(2L, 9L)] // An own change whose compensation is not the entry just before the marker.
    public void should_tag_no_entry_as_an_undo_when_none_sits_just_before_the_marker(long changeId, long markerSequence)
    {
        var first = ItemReserveHistory.Reduce(new ItemReserveSet(workspace, Item, 5, "raid"), null, At(2))!;
        var history = ItemReserveHistory.Reduce(new ItemReserveSet(workspace, Item, 8, "raid"), first, At(3))!;

        var after = ItemReserveHistory.Reduce(new StreamChangeUndone(changeId), history, At(markerSequence))!;

        after.Entries.Any(entry => entry.UndoOf is not null).ShouldBeFalse();
        after.Entries.Where(entry => entry.Undone).Select(entry => entry.Id)
            .SequenceEqual(history.Entries.Where(entry => entry.Id == changeId).Select(entry => entry.Id)).ShouldBeTrue();
    }
}
