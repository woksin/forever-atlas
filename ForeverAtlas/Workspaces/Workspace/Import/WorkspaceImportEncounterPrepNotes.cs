using ForeverAtlas.Progression.EncounterPrep.Saving;
using ForeverAtlas.Workspaces.Workspace.Exporting;

namespace ForeverAtlas.Workspaces.Workspace.Import;

public sealed partial record WorkspaceImportPlan
{
    sealed partial class Builder
    {
        string? AddEncounterPrepNotes()
        {
            if (export.EncounterPrepNotes is not { Length: > 0 } notes) return null;
            if (!EncounterPrepNoteBackup.Valid(notes)) return $"The encounter prep notes section {Invalid}";

            foreach (var note in notes)
                Events.Add(new(workspace, new EncounterPrepNoteSaved(workspace, note.Trimmed())));

            Sections.Add(new(WorkspaceImportSections.EncounterPrepNotes, notes.Length, 0));
            return null;
        }
    }
}
