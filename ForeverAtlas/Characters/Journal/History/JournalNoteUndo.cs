using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using ForeverAtlas.Characters.Journal.Adding;
using ForeverAtlas.Characters.Journal.Deleting;
using ForeverAtlas.Characters.Journal.Listing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes.Undoing;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Characters.Journal.History;

static class JournalNoteUndo
{
    /// <summary>
    /// Decides the undo of a journal note change that is available: the note is deleted when the change added it,
    /// otherwise it is returned to exactly its earlier state. It is refused when the workspace is not active, the note
    /// is no longer as the change left it, the character of the earlier note is no longer in the workspace, or a
    /// deleted note would come back into a full workspace.
    /// </summary>
    /// <param name="workspace">The workspace of the command.</param>
    /// <param name="change">The change to undo.</param>
    /// <param name="notes">The notes of the workspace now.</param>
    /// <returns>The compensating event, or the refusal.</returns>
    internal static (object? Compensation, UndoProblem? Problem) Decide(WorkspaceContents? workspace, JournalNoteEntry change, JournalNoteBook? notes)
    {
        if (workspace is not { IsDeleted: false }) return (null, UndoProblem.WorkspaceInactive);
        if (!JournalNote.Same(notes?.Find(change.NoteId), change.After)) return (null, UndoProblem.StateChanged);
        if (change.Before is not { } prior) return (new JournalNoteDeleted(change.NoteId), null);
        if (!WorkspaceContents.OwnsCharacter(workspace, prior.CharacterId)) return (null, UndoProblem.StateChanged);
        if (change.After is null && notes?.Notes.Length >= JournalNoteBook.MaximumNotes) return (null, UndoProblem.JournalNoteLimit);
        return (new JournalNoteRestored(prior), null);
    }
}

// Protocol-only protected reads of the undo plan, like those in UndoDependencies: the history and the notes of the workspace stream.
[Command, ProtocolOnly]
internal sealed record ReadUndoJournalNoteHistory(WorkspaceId WorkspaceSource)
{
    public UndoSnapshot<JournalNoteHistory> Handle([LookUpBy(nameof(WorkspaceSource))] JournalNoteHistory? history) => UndoReadProtection.Snapshot(history);
}

[Command, ProtocolOnly]
internal sealed record ReadUndoJournalNoteBook(WorkspaceId WorkspaceSource)
{
    public UndoSnapshot<JournalNoteBook> Handle([LookUpBy(nameof(WorkspaceSource))] JournalNoteBook? notes) => UndoReadProtection.Snapshot(notes);
}
