using ForeverAtlas.Farming.Places;
using ForeverAtlas.Farming.Places.History;
using ForeverAtlas.Farming.Places.Listing;
using ForeverAtlas.Farming.Places.Removing;
using ForeverAtlas.Farming.Places.Saving;
using ForeverAtlas.Goals.Tree;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes.Undoing;

namespace ForeverAtlas.Specs.Farming.Places.History.for_PlaceNoteUndo;

public class when_deciding_the_undo_of_a_place_note_change
{
    static readonly WorkspaceId workspace = WorkspaceId.New();
    static readonly PlaceNoteId id = new(Guid.NewGuid());
    static readonly Guid goal = Guid.NewGuid();
    static readonly PlaceNote earlier = Note("Elwynn Forest", DateTimeOffset.UnixEpoch);
    static readonly PlaceNote later = Note("Westfall", DateTimeOffset.UnixEpoch.AddHours(1));
    static readonly PlaceNote attached = Note("Elwynn Forest", DateTimeOffset.UnixEpoch, new(PlaceAttachmentKind.Goal, goal.ToString("D")));
    static readonly PlaceNote stillAttached = Note("Westfall", DateTimeOffset.UnixEpoch.AddHours(1), new(PlaceAttachmentKind.Goal, goal.ToString("D")));

    // The change, the notes now and the goals now give the compensation.
    public static TheoryData<string, PlaceNoteEntry, PlaceNoteBook?, GoalTree?, object> Undos => new()
    {
        { "an added note is removed", Change(PlaceNoteChangeKind.Added, null, later), Book(later), null, new PlaceNoteRemoved(id) },
        { "an edited note gets its earlier details and save time back", Change(PlaceNoteChangeKind.Edited, earlier, later), Book(later), null, Restored(earlier) },
        { "a removed note is put back", Change(PlaceNoteChangeKind.Removed, earlier, null), Book(), null, Restored(earlier) },
        { "a removed note is put back when there never was a book", Change(PlaceNoteChangeKind.Removed, earlier, null), null, null, Restored(earlier) },
        { "the earlier goal is still in the workspace", Change(PlaceNoteChangeKind.Edited, attached, later), Book(later), Goals(goal), Restored(attached) },
        { "the attachment is the one the note already has", Change(PlaceNoteChangeKind.Edited, attached, stillAttached), Book(stillAttached), Goals(), Restored(attached) }
    };

    // The refusal is named by its member of UndoProblem, which carries the legacy words and reason code.
    public static TheoryData<string, bool, PlaceNoteEntry, PlaceNoteBook?, GoalTree?, string> Refusals => new()
    {
        { "the workspace is deleted", false, Change(PlaceNoteChangeKind.Added, null, later), Book(later), null, nameof(UndoProblem.WorkspaceInactive) },
        { "the note was changed afterwards", true, Change(PlaceNoteChangeKind.Added, null, later), Book(earlier), null, nameof(UndoProblem.StateChanged) },
        { "the added note is already gone", true, Change(PlaceNoteChangeKind.Added, null, later), Book(), null, nameof(UndoProblem.StateChanged) },
        { "the removed note is there again", true, Change(PlaceNoteChangeKind.Removed, earlier, null), Book(later), null, nameof(UndoProblem.StateChanged) },
        { "the workspace is full", true, Change(PlaceNoteChangeKind.Removed, earlier, null), Full(), null, nameof(UndoProblem.PlaceNoteLimit) },
        { "the earlier goal is gone", true, Change(PlaceNoteChangeKind.Edited, attached, later), Book(later), Goals(), nameof(UndoProblem.PlaceNoteGoalGone) },
        { "the earlier goal is gone and there are no goals at all", true, Change(PlaceNoteChangeKind.Removed, attached, null), Book(), null, nameof(UndoProblem.PlaceNoteGoalGone) }
    };

    static PlaceNote Note(string zone, DateTimeOffset savedAt, PlaceAttachment? attachment = null) =>
        new(id, new(new PlaceZone(zone), null, null, new PlaceNoteText("A note"), attachment), savedAt);

    static PlaceNoteEntry Change(PlaceNoteChangeKind kind, PlaceNote? before, PlaceNote? after) => new(4, DateTimeOffset.UnixEpoch, kind, id, before, after);

    static PlaceNoteBook Book(params PlaceNote[] notes) => new(workspace, notes);

    static PlaceNoteBook Full() => new(workspace,
        [.. Enumerable.Range(0, PlaceNoteBook.MaximumNotes).Select(_ => later with { Id = new PlaceNoteId(Guid.NewGuid()) })]);

    static GoalTree Goals(params Guid[] goals) => new(workspace,
        [.. goals.Select(goalId => new AccountGoal(goalId, "A goal", null!, [], null, null, [], DateTimeOffset.UnixEpoch, null))], false);

    static UndoProblem Problem(string name) => name switch
    {
        nameof(UndoProblem.WorkspaceInactive) => UndoProblem.WorkspaceInactive,
        nameof(UndoProblem.StateChanged) => UndoProblem.StateChanged,
        nameof(UndoProblem.PlaceNoteLimit) => UndoProblem.PlaceNoteLimit,
        nameof(UndoProblem.PlaceNoteGoalGone) => UndoProblem.PlaceNoteGoalGone,
        _ => throw new ArgumentOutOfRangeException(nameof(name), name, "Unknown refusal.")
    };

    static PlaceNoteRestored Restored(PlaceNote note) => new(note.Id, note.Details, note.SavedAt);

    // The first member names the case in the runner's output.
    [Theory]
    [MemberData(nameof(Undos))]
    public void should_write_the_earlier_state_back_when(string reason, PlaceNoteEntry change, PlaceNoteBook? notes, GoalTree? goals, object expected)
    {
        var (compensation, problem) = PlaceNoteUndo.Decide(true, change, notes, goals);

        reason.ShouldNotBeNull();
        problem.ShouldBeNull();
        compensation.ShouldEqual(expected);
    }

    [Theory]
    [MemberData(nameof(Refusals))]
    public void should_refuse_with_the_legacy_reason_when(
        string reason, bool workspaceIsActive, PlaceNoteEntry change, PlaceNoteBook? notes, GoalTree? goals, string expected)
    {
        var (compensation, problem) = PlaceNoteUndo.Decide(workspaceIsActive, change, notes, goals);

        reason.ShouldNotBeNull();
        compensation.ShouldBeNull();
        problem.ShouldEqual(Problem(expected));
    }
}
