using ForeverAtlas.Agenda.Pvp.NoteSetting;

namespace ForeverAtlas.Workspaces.Workspace.Exporting;

/// <summary>The single player-entered holiday bonus week note in a workspace backup.</summary>
public record PvpBonusWeekNoteExport(string ResetDate, string Text)
{
    internal static PvpBonusWeekNoteExport? From(PvpBonusWeekNote? note) =>
        note is null ? null : new(note.ResetDate, note.Text);

    internal bool IsValid() => PvpBonusWeekNote.IsResetDate(ResetDate) &&
        Text is { Length: <= PvpBonusWeekNote.MaximumTextLength } && !string.IsNullOrWhiteSpace(Text);
}
