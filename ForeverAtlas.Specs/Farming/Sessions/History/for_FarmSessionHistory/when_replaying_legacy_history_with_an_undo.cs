using Cratis.Chronicle.Events;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Farming;
using ForeverAtlas.Farming.Routes.LinkingSession;
using ForeverAtlas.Farming.Sessions.History;
using ForeverAtlas.Farming.Sessions.Noting;
using ForeverAtlas.Farming.Sessions.Starting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes.Journal;

namespace ForeverAtlas.Specs.Farming.Sessions.History.for_FarmSessionHistory;

public class when_replaying_legacy_history_with_an_undo
{
    static readonly DateTimeOffset now = DateTimeOffset.UnixEpoch.AddHours(1);

    [Fact]
    public void should_yield_the_rows_the_legacy_journal_yields_for_the_same_events()
    {
        var workspace = WorkspaceId.New();
        var session = FarmSessionId.New();
        var character = CharacterId.New();
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        EventContext At(ulong sequence) => EventContext.EmptyWithEventSourceId(session) with { Occurred = DateTimeOffset.UnixEpoch, SequenceNumber = sequence };

        var started = new FarmSessionStarted(workspace, character, null, FarmSessionSource.Manual, null);
        var legacy = StreamChanges.Reduce(started, null, At(0));
        var history = FarmSessionHistory.Reduce(started, null, At(0));
        ulong sequence = 0;
        foreach (var note in new[] { "first", "second" })
        {
            legacy = StreamChanges.Reduce(new FarmSessionNoteAdded(note), legacy, At(++sequence));
            history = FarmSessionHistory.Reduce(new FarmSessionNoteAdded(note), history, At(sequence));
        }

        // Linking the version already linked is no change, so the repeated link leaves no row.
        foreach (var version in new Guid?[] { first, first, second })
        {
            legacy = StreamChanges.Reduce(new FarmSessionRouteVersionLinked(version), legacy, At(++sequence));
            history = FarmSessionHistory.Reduce(new FarmSessionRouteVersionLinked(version), history, At(sequence));
        }

        // Undoing the second note: its removal, then the marker.
        legacy = StreamChanges.Reduce(new FarmSessionNoteRemoved(1), legacy, At(6));
        history = FarmSessionHistory.Reduce(new FarmSessionNoteRemoved(1), history, At(6));
        legacy = StreamChanges.Reduce(new StreamChangeUndone(2), legacy)!;
        history = FarmSessionHistory.Reduce(new StreamChangeUndone(2), history, At(7))!;

        var rows = history.ToChanges().ToArray();
        rows.Length.ShouldEqual(legacy.Entries.Length);
        for (var index = 0; index < legacy.Entries.Length; index++)
        {
            var expected = legacy.Entries[index];
            var actual = rows[index];
            actual.StreamId.ShouldEqual(legacy.Id);
            actual.Id.ShouldEqual(expected.Id);
            actual.At.ShouldEqual(expected.At);
            actual.LegacyKind!.Value.ShouldEqual(expected.Kind);
            actual.OwnerId.ShouldEqual(expected.OwnerId);
            actual.Label.ShouldEqual(expected.Label);
            actual.ItemId.ShouldBeNull();
            actual.Undone.ShouldEqual(expected.Undone);
            actual.UndoOf.ShouldEqual(expected.UndoOf);
            actual.AvailabilityAt(now).ShouldEqual(legacy.AvailabilityOf(expected, now));
        }
    }
}
