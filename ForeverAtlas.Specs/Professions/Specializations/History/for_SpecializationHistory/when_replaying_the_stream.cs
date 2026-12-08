using Cratis.Chronicle.Events;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Professions.Specializations.History;
using ForeverAtlas.Professions.Specializations.Recording;
using ForeverAtlas.Specs.Progression;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes.Journal;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Specs.Professions.Specializations.History.for_SpecializationHistory;

public class when_replaying_the_stream
{
    const string Alchemy = "alchemy";
    const string Tailoring = "tailoring";

    static readonly WorkspaceId _workspace = WorkspaceId.New();
    static readonly CharacterId _character = CharacterId.New();

    static EventContext At(ulong sequence) => EventContext.EmptyWithEventSourceId(_character) with { Occurred = DateTimeOffset.UnixEpoch, SequenceNumber = sequence };

    static ProfessionSpecializationRecorded Recorded(string profession, string name) => new(_workspace, new(profession, name, null));

    static SpecializationHistory TwoNotes() => SpecializationHistory.Reduce(
        Recorded(Tailoring, "Shadoweave"), SpecializationHistory.Reduce(Recorded(Alchemy, "Transmutation"), null, At(3)), At(4))!;

    static WorkspaceContents Owning(WorkspaceId workspace) => new(workspace, false, [_character.Value], []);

    [Fact]
    public void should_yield_the_rows_the_legacy_journal_yields_for_the_same_events()
    {
        StreamChanges? legacy = null;
        SpecializationHistory? history = null;
        void Record(ulong sequence, string profession, string name)
        {
            legacy = StreamChanges.Reduce(Recorded(profession, name), legacy, At(sequence));
            history = SpecializationHistory.Reduce(Recorded(profession, name), history, At(sequence));
        }

        void Clear(ulong sequence, string profession)
        {
            legacy = StreamChanges.Reduce(new ProfessionSpecializationCleared(_workspace, profession), legacy, At(sequence));
            history = SpecializationHistory.Reduce(new ProfessionSpecializationCleared(_workspace, profession), history, At(sequence));
        }

        // Clearing a note that is not there, or recording the note already there, changes nothing and is not a row.
        Clear(2, Alchemy);
        Record(3, Alchemy, "Transmutation");
        Record(4, Tailoring, "Shadoweave");
        Record(5, Alchemy, "Elixirs");
        Record(6, Alchemy, "Elixirs");
        Clear(7, Tailoring);
        Clear(8, Tailoring);
        Record(9, Alchemy, "Transmutation");
        legacy = StreamChanges.Reduce(new StreamChangeUndone(5), legacy)!;
        history = SpecializationHistory.Reduce(new StreamChangeUndone(5), history, At(10))!;

        history.ToChanges().ShouldRenderAs(legacy, new SpecializationChangeSource(), _workspace, Owning(_workspace));
        history.Entries.Select(entry => (entry.Profession.Value, entry.Before, entry.After))
            .SequenceEqual(legacy.Entries.Select(entry => (entry.Specialization!.ProfessionKey, entry.Specialization.Before, entry.Specialization.After)))
            .ShouldBeTrue();
    }

    [Fact]
    public void should_only_take_the_entry_just_before_the_marker_as_the_undo()
    {
        // Another slice's compensation sits between the newest note change and the marker.
        var undone = SpecializationHistory.Reduce(new StreamChangeUndone(3), TwoNotes(), At(9))!;

        undone.Entries.Single(entry => entry.Undone).Id.ShouldEqual(3L);
        undone.Entries.Count(entry => entry.UndoOf is not null).ShouldEqual(0);
    }

    [Fact]
    public void should_leave_every_entry_as_it_was_for_a_marker_of_another_slice()
    {
        var history = TwoNotes();

        var after = SpecializationHistory.Reduce(new StreamChangeUndone(1), history, At(9))!;

        after.Entries.SequenceEqual(history.Entries).ShouldBeTrue();
    }

    [Fact]
    public void should_forget_the_history_with_its_character() =>
        SpecializationHistory.Reduce(new WorkspaceItemRemoved(), TwoNotes()).ShouldBeNull();

    [Fact]
    public void should_list_the_changes_in_the_workspace_they_were_recorded_in() =>
        TwoNotes().ToChanges().ListedIn(new SpecializationChangeSource(), _workspace, Owning(_workspace)).ShouldEqual(2);

    [Fact]
    public void should_not_list_the_changes_in_another_workspace()
    {
        // The other workspace lists the character too; the changes still name the workspace they were recorded in.
        var other = WorkspaceId.New();

        TwoNotes().ToChanges().ListedIn(new SpecializationChangeSource(), other, Owning(other)).ShouldEqual(0);
    }
}
