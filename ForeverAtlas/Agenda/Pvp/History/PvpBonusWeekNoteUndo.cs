using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using ForeverAtlas.Agenda.Pvp.NoteSetting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes.Undoing;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Agenda.Pvp.History;

static class PvpBonusWeekNoteUndo
{
    /// <summary>
    /// The event that writes the earlier note back, or the reason the undo is refused: the workspace must be active,
    /// the note must still be as the change left it, and a demo workspace is never written.
    /// </summary>
    /// <param name="workspace">The workspace of the command.</param>
    /// <param name="change">The change to undo.</param>
    /// <param name="note">The note as it is now.</param>
    /// <returns>The compensation, or the problem.</returns>
    internal static (PvpBonusWeekNoteSet? Compensation, UndoProblem? Problem) Decide(
        WorkspaceContents? workspace, PvpBonusWeekNoteEntry change, PvpBonusWeekNote? note)
    {
        if (workspace is not { IsDeleted: false }) return (null, UndoProblem.WorkspaceInactive);
        if (note != change.After) return (null, UndoProblem.StateChanged);
        if (workspace.IsDemo) return (null, UndoProblem.WorkspaceDemo);
        return (new PvpBonusWeekNoteSet(change.Before?.ResetDate, change.Before?.Text), null);
    }
}

// Protocol-only protected reads of the undo plan, like those in UndoDependencies: the history and the note of the workspace stream.
[Command, ProtocolOnly]
internal sealed record ReadUndoPvpBonusWeekNoteHistory(WorkspaceId WorkspaceSource)
{
    public UndoSnapshot<PvpBonusWeekNoteHistory> Handle([LookUpBy(nameof(WorkspaceSource))] PvpBonusWeekNoteHistory? history) => UndoReadProtection.Snapshot(history);
}

[Command, ProtocolOnly]
internal sealed record ReadUndoPvpBonusWeekNoteState(WorkspaceId WorkspaceSource)
{
    public UndoSnapshot<PvpBonusWeekNote> Handle([LookUpBy(nameof(WorkspaceSource))] PvpBonusWeekNote? note) => UndoReadProtection.Snapshot(note);
}
