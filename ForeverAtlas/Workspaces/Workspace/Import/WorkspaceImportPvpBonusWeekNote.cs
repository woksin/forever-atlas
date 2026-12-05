using ForeverAtlas.Agenda.Pvp.NoteSetting;

namespace ForeverAtlas.Workspaces.Workspace.Import;

public sealed partial record WorkspaceImportPlan
{
    sealed partial class Builder
    {
        string? AddPvpBonusWeekNote()
        {
            if (export.PvpBonusWeekNote is not { } note) return null;
            if (!note.IsValid()) return $"The PvP bonus week note {Invalid}";

            Events.Add(new(workspace, new PvpBonusWeekNoteSet(note.ResetDate, note.Text.Trim())));
            Sections.Add(new(WorkspaceImportSections.PvpBonusWeekNote, 1, 0));
            return null;
        }
    }
}
