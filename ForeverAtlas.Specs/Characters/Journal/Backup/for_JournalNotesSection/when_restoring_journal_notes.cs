using System.Text.Json;
using ForeverAtlas.Characters.Journal.Backup;
using ForeverAtlas.Characters.Journal.Listing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Specs.Characters.Journal.Backup.for_JournalNotesSection;

public class when_restoring_journal_notes : Specification
{
    readonly JournalNotesSection _section = new(null!, null!, null!);
    BackupSectionPlan _merged = null!;
    BackupSectionPlan _oversized = null!;

    void Because()
    {
        var notes = JsonSerializer.SerializeToElement(Enumerable.Range(0, JournalNoteBook.MaximumNotes + 1).Select(_ => new { }).ToArray());
        var workspace = WorkspaceId.New();
        _merged = _section.Restore(notes, new BackupRestoreContext { Workspace = workspace, IsMerge = true, Character = _ => null });
        _oversized = _section.Restore(notes, new BackupRestoreContext { Workspace = workspace, Character = _ => null });
    }

    [Fact]
    public void should_never_add_private_notes_in_a_merge() =>
        (_merged.Events.Count, _merged.Refusal, _merged.Summaries!.Count).ShouldEqual((0, null, 0));

    [Fact]
    public void should_refuse_more_notes_than_a_journal_holds() =>
        _oversized.Refusal.ShouldEqual("The character journal section is not something Forever Atlas would have exported, so nothing was imported.");
}
