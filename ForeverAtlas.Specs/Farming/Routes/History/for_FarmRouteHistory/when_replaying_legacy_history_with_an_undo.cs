using Cratis.Chronicle.Events;
using ForeverAtlas.Farming.Routes;
using ForeverAtlas.Farming.Routes.History;
using ForeverAtlas.Farming.Routes.SavingAuthored;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes.Journal;

namespace ForeverAtlas.Specs.Farming.Routes.History.for_FarmRouteHistory;

public class when_replaying_legacy_history_with_an_undo
{
    static readonly DateTimeOffset now = DateTimeOffset.UnixEpoch.AddHours(1);
    static readonly WorkspaceId workspace = WorkspaceId.New();

    static EventContext At(ulong sequence) => EventContext.EmptyWithEventSourceId(workspace) with { Occurred = DateTimeOffset.UnixEpoch, SequenceNumber = sequence };

    static FarmRouteVersionSaved Saved(Guid route, Guid version, Guid? previous, string name) =>
        new(route, new(version, new FarmRouteDefinition(name, "1.15.7", "Start", "End", ["Zone"], [], null, null, null, null, null, null, null, null, null)), previous);

    [Fact]
    public void should_yield_the_rows_the_legacy_journal_yields_for_the_same_events()
    {
        var route = Guid.NewGuid();
        var other = Guid.NewGuid();
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        var events = new object[]
        {
            Saved(route, first, null, "Loop"), Saved(other, Guid.NewGuid(), null, "Other loop"), Saved(route, second, first, "Longer loop"),
            new FarmRouteCurrentVersionRestored(route, first), new StreamChangeUndone(5)
        };
        StreamChanges? legacy = null;
        FarmRouteHistory? history = null;
        ulong sequence = 3;
        foreach (var appended in events)
        {
            var context = At(sequence++);
            (legacy, history) = appended switch
            {
                FarmRouteVersionSaved saved => (StreamChanges.Reduce(saved, legacy, context), FarmRouteHistory.Reduce(saved, history, context)),
                FarmRouteCurrentVersionRestored restored => (StreamChanges.Reduce(restored, legacy, context), FarmRouteHistory.Reduce(restored, history, context)),
                StreamChangeUndone undone => (StreamChanges.Reduce(undone, legacy), FarmRouteHistory.Reduce(undone, history, context)),
                _ => (legacy, history)
            };
        }

        var rows = history!.ToChanges().ToArray();
        rows.Length.ShouldEqual(legacy!.Entries.Length);
        for (var index = 0; index < legacy.Entries.Length; index++)
        {
            var expected = legacy.Entries[index];
            var actual = rows[index];
            actual.StreamId.ShouldEqual(legacy.Id);
            actual.Id.ShouldEqual(expected.Id);
            actual.At.ShouldEqual(expected.At);
            actual.LegacyKind!.Value.ShouldEqual(expected.Kind);
            actual.OwnerId.ShouldBeNull();
            actual.Label.ShouldEqual(expected.Label);
            actual.ItemId.ShouldBeNull();
            actual.Undone.ShouldEqual(expected.Undone);
            actual.UndoOf.ShouldEqual(expected.UndoOf);
            actual.AvailabilityAt(now).ShouldEqual(legacy.AvailabilityOf(expected, now));
            (history.Entries[index].Before?.Value).ShouldEqual(expected.FarmRoute!.Before);
            (history.Entries[index].After?.Value).ShouldEqual(expected.FarmRoute!.After);
        }
    }

    [Fact]
    public void should_leave_every_entry_as_it_was_when_the_marker_names_a_change_of_another_slice()
    {
        var history = FarmRouteHistory.Reduce(Saved(Guid.NewGuid(), Guid.NewGuid(), null, "Loop"), null, At(3));

        // The marker's own compensation is another slice's event at sequence 8; the saved version is not adjacent to it.
        var after = FarmRouteHistory.Reduce(new StreamChangeUndone(1), history, At(9))!;

        after.Entries.SequenceEqual(history.Entries).ShouldBeTrue();
    }
}
