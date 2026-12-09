using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Journal;
using ForeverAtlas.Characters.Journal.Adding;
using ForeverAtlas.Characters.Journal.Deleting;
using ForeverAtlas.Characters.Journal.History;
using ForeverAtlas.Characters.Journal.Listing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes.Undoing;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Specs.Characters.Journal.History.for_JournalNoteUndo;

public class when_deciding_the_undo_of_a_journal_note_change
{
    static readonly WorkspaceId workspace = WorkspaceId.New();
    static readonly JournalNoteId id = new(Guid.NewGuid());
    static readonly CharacterId character = new(Guid.NewGuid());
    static readonly JournalNote earlier = Note("First words", null, null);
    static readonly JournalNote later = Note("Second words", DateTimeOffset.UnixEpoch.AddHours(1), null);
    static readonly JournalNote pinned = Note("First words", null, DateTimeOffset.UnixEpoch.AddHours(2));
    static readonly WorkspaceContents active = new(workspace, false, [character.Value], []);

    // The change and the notes now give the compensation.
    public static TheoryData<string, JournalNoteEntry, JournalNoteBook?, object> Undos => new()
    {
        { "an added note is deleted", Change(JournalNoteChangeKind.Added, null, later), Book(later), new JournalNoteDeleted(id) },
        { "an edited note gets its earlier state back", Change(JournalNoteChangeKind.Edited, earlier, later), Book(later), new JournalNoteRestored(earlier) },
        { "a pinned note gets its earlier state back", Change(JournalNoteChangeKind.PinChanged, earlier, pinned), Book(pinned), new JournalNoteRestored(earlier) },
        { "a deleted note is put back", Change(JournalNoteChangeKind.Deleted, earlier, null), Book(), new JournalNoteRestored(earlier) },
        { "a deleted note is put back when there never was a book", Change(JournalNoteChangeKind.Deleted, earlier, null), null, new JournalNoteRestored(earlier) },
        { "an edited note in a full workspace takes no new place", Change(JournalNoteChangeKind.Edited, earlier, later), Full(later), new JournalNoteRestored(earlier) }
    };

    // The refusal is named by its member of UndoProblem, which carries the legacy words and reason code.
    public static TheoryData<string, WorkspaceContents?, JournalNoteEntry, JournalNoteBook?, string> Refusals => new()
    {
        { "the workspace is deleted", active with { IsDeleted = true }, Change(JournalNoteChangeKind.Added, null, later), Book(later), nameof(UndoProblem.WorkspaceInactive) },
        { "there is no workspace", null, Change(JournalNoteChangeKind.Added, null, later), Book(later), nameof(UndoProblem.WorkspaceInactive) },
        { "the note was changed afterwards", active, Change(JournalNoteChangeKind.Added, null, later), Book(pinned), nameof(UndoProblem.StateChanged) },
        { "the added note is already gone", active, Change(JournalNoteChangeKind.Added, null, later), Book(), nameof(UndoProblem.StateChanged) },
        { "the deleted note is there again", active, Change(JournalNoteChangeKind.Deleted, earlier, null), Book(later), nameof(UndoProblem.StateChanged) },
        { "the character of the earlier note left the workspace", active with { CharacterIds = [] }, Change(JournalNoteChangeKind.Edited, earlier, later), Book(later), nameof(UndoProblem.StateChanged) },
        { "the workspace is full", active, Change(JournalNoteChangeKind.Deleted, earlier, null), Full(), nameof(UndoProblem.JournalNoteLimit) }
    };

    static JournalNote Note(string text, DateTimeOffset? editedAt, DateTimeOffset? pinnedAt) =>
        new(id, character, new(new JournalNoteText(text), [new JournalTag("raid")], null, null), DateTimeOffset.UnixEpoch, editedAt, pinnedAt);

    static JournalNoteEntry Change(JournalNoteChangeKind kind, JournalNote? before, JournalNote? after) => new(4, DateTimeOffset.UnixEpoch, kind, id, before, after);

    static JournalNoteBook Book(params JournalNote[] notes) => new(workspace, notes);

    static JournalNoteBook Full(params JournalNote[] notes) => new(workspace,
        [.. notes, .. Enumerable.Range(0, JournalNoteBook.MaximumNotes - notes.Length).Select(_ => later with { Id = new JournalNoteId(Guid.NewGuid()) })]);

    static UndoProblem Problem(string name) => name switch
    {
        nameof(UndoProblem.WorkspaceInactive) => UndoProblem.WorkspaceInactive,
        nameof(UndoProblem.StateChanged) => UndoProblem.StateChanged,
        nameof(UndoProblem.JournalNoteLimit) => UndoProblem.JournalNoteLimit,
        _ => throw new ArgumentOutOfRangeException(nameof(name), name, "Unknown refusal.")
    };

    // The first member names the case in the runner's output.
    [Theory]
    [MemberData(nameof(Undos))]
    public void should_write_the_earlier_state_back_when(string reason, JournalNoteEntry change, JournalNoteBook? notes, object expected)
    {
        var (compensation, problem) = JournalNoteUndo.Decide(active, change, notes);

        reason.ShouldNotBeNull();
        problem.ShouldBeNull();
        compensation.ShouldEqual(expected);
    }

    [Theory]
    [MemberData(nameof(Refusals))]
    public void should_refuse_with_the_legacy_reason_when(
        string reason, WorkspaceContents? contents, JournalNoteEntry change, JournalNoteBook? notes, string expected)
    {
        var (compensation, problem) = JournalNoteUndo.Decide(contents, change, notes);

        reason.ShouldNotBeNull();
        compensation.ShouldBeNull();
        problem.ShouldEqual(Problem(expected));
    }
}
