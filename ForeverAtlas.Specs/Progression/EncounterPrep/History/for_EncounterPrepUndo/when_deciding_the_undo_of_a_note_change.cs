using ForeverAtlas.Progression.EncounterPrep;
using ForeverAtlas.Progression.EncounterPrep.History;
using ForeverAtlas.Progression.EncounterPrep.Listing;
using ForeverAtlas.Progression.EncounterPrep.Removing;
using ForeverAtlas.Progression.EncounterPrep.Saving;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes.Undoing;

namespace ForeverAtlas.Specs.Progression.EncounterPrep.History.for_EncounterPrepUndo;

public class when_deciding_the_undo_of_a_note_change
{
    static readonly WorkspaceId _workspace = WorkspaceId.New();
    static readonly EncounterPrepKey _key = new("Fixture Keep", "Fixture Warden", "Fire");

    static EncounterPrepNote Note(string text) => new(_key, text);

    static EncounterPrepEntry Change(EncounterPrepNote? before, EncounterPrepNote? after) => new(3, DateTimeOffset.UnixEpoch, _key, before, after);

    static EncounterPrepBook Book(params EncounterPrepNote[] notes) => new(_workspace, notes);

    [Fact]
    public void should_write_the_earlier_note_back_when_a_note_replaced_it()
    {
        var (compensation, problem) = EncounterPrepUndo.Decide(_workspace.Value, _workspace, false, Change(Note("Kite."), Note("Tank.")), Book(Note("Tank.")));

        problem.ShouldBeNull();
        compensation.ShouldEqual(new EncounterPrepNoteSaved(_workspace, Note("Kite.")));
    }

    [Fact]
    public void should_remove_the_note_when_the_change_wrote_the_first_one()
    {
        var (compensation, problem) = EncounterPrepUndo.Decide(_workspace.Value, _workspace, false, Change(null, Note("Tank.")), Book(Note("Tank.")));

        problem.ShouldBeNull();
        compensation.ShouldEqual(new EncounterPrepNoteRemoved(_workspace, _key));
    }

    [Fact]
    public void should_write_the_note_back_when_the_change_removed_it()
    {
        var (compensation, problem) = EncounterPrepUndo.Decide(_workspace.Value, _workspace, false, Change(Note("Kite."), null), Book());

        problem.ShouldBeNull();
        compensation.ShouldEqual(new EncounterPrepNoteSaved(_workspace, Note("Kite.")));
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void should_refuse_in_a_demo_workspace_and_on_a_stream_that_is_not_the_workspace(bool isDemo, bool anotherStream)
    {
        var (compensation, problem) = EncounterPrepUndo.Decide(
            anotherStream ? Guid.NewGuid() : _workspace.Value, _workspace, isDemo, Change(Note("Kite."), Note("Tank.")), Book(Note("Tank.")));

        compensation.ShouldBeNull();
        problem.ShouldEqual(UndoProblem.StateChanged);
    }

    [Fact]
    public void should_refuse_when_the_note_is_no_longer_as_the_change_left_it()
    {
        var (compensation, problem) = EncounterPrepUndo.Decide(_workspace.Value, _workspace, false, Change(Note("Kite."), Note("Tank.")), Book(Note("Heal.")));

        compensation.ShouldBeNull();
        problem.ShouldEqual(UndoProblem.StateChanged);
    }

    [Fact]
    public void should_refuse_writing_a_removed_note_back_when_the_book_is_full()
    {
        var others = Enumerable.Range(0, EncounterPrepBook.MaximumEntries)
            .Select(index => new EncounterPrepNote(new("Fixture Keep", $"Fixture Boss {index}", "Fire"), "Kite.")).ToArray();

        var (compensation, problem) = EncounterPrepUndo.Decide(_workspace.Value, _workspace, false, Change(Note("Kite."), null), Book(others));

        compensation.ShouldBeNull();
        problem.ShouldEqual(UndoProblem.StateChanged);
    }
}
