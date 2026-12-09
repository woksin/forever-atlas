using Cratis.Chronicle.Events;
using ForeverAtlas.Progression.EncounterPrep;
using ForeverAtlas.Progression.EncounterPrep.History;
using ForeverAtlas.Progression.EncounterPrep.Removing;
using ForeverAtlas.Progression.EncounterPrep.Saving;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes.Journal;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Specs.Progression.EncounterPrep.History.for_EncounterPrepHistory;

public class when_replaying_the_stream
{
    static readonly WorkspaceId _workspace = WorkspaceId.New();
    static readonly EncounterPrepKey _first = new("Fixture Keep", "Fixture Warden", "Fire");
    static readonly EncounterPrepKey _second = new("Fixture Keep", "Fixture Archivist", "Frost");

    static EventContext At(ulong sequence) => EventContext.EmptyWithEventSourceId(_workspace) with { Occurred = DateTimeOffset.UnixEpoch, SequenceNumber = sequence };

    static EncounterPrepHistory TwoNotes()
    {
        var history = EncounterPrepHistory.Reduce(new EncounterPrepNoteSaved(_workspace, new(_first, "Kite the adds.")), null, At(3));
        return EncounterPrepHistory.Reduce(new EncounterPrepNoteSaved(_workspace, new(_second, "Save cooldowns.")), history, At(4));
    }

    [Fact]
    public void should_yield_the_rows_the_legacy_journal_yields_for_the_same_events()
    {
        var saved = new EncounterPrepNoteSaved(_workspace, new(_first, "Kite the adds."));
        var other = new EncounterPrepNoteSaved(_workspace, new(_second, "Save cooldowns."));
        var removed = new EncounterPrepNoteRemoved(_workspace, _first);

        var legacy = StreamChanges.Reduce(saved, null, At(3));
        var history = EncounterPrepHistory.Reduce(saved, null, At(3));
        legacy = StreamChanges.Reduce(other, legacy, At(4));
        history = EncounterPrepHistory.Reduce(other, history, At(4));
        legacy = StreamChanges.Reduce(removed, legacy, At(5));
        history = EncounterPrepHistory.Reduce(removed, history, At(5));
        legacy = StreamChanges.Reduce(new StreamChangeUndone(3), legacy)!;
        history = EncounterPrepHistory.Reduce(new StreamChangeUndone(3), history, At(6))!;

        history.ToChanges().ShouldRenderAs(legacy, new EncounterPrepChangeSource(), _workspace, new WorkspaceContents(_workspace, false, [], []));
        history.Entries.Select(entry => (entry.Before, entry.After))
            .SequenceEqual(legacy.Entries.Select(entry => (entry.EncounterPrep!.Before, entry.EncounterPrep.After))).ShouldBeTrue();
    }

    [Fact]
    public void should_only_take_the_entry_just_before_the_marker_as_the_undo()
    {
        // Another slice's compensation sits between the newest note change and the marker.
        var undone = EncounterPrepHistory.Reduce(new StreamChangeUndone(3), TwoNotes(), At(9))!;

        undone.Entries.Single(entry => entry.Undone).Id.ShouldEqual(3L);
        undone.Entries.Count(entry => entry.UndoOf is not null).ShouldEqual(0);
    }

    [Fact]
    public void should_leave_every_entry_as_it_was_for_a_marker_of_another_slice()
    {
        var history = TwoNotes();

        var after = EncounterPrepHistory.Reduce(new StreamChangeUndone(1), history, At(9))!;

        after.Entries.SequenceEqual(history.Entries).ShouldBeTrue();
    }

    [Fact]
    public void should_forget_the_history_with_its_workspace() =>
        EncounterPrepHistory.Reduce(new WorkspaceDeleted(), TwoNotes()).ShouldBeNull();
}
