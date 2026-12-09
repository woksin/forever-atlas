using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using ForeverAtlas.Farming.Places.Listing;
using ForeverAtlas.Farming.Places.Removing;
using ForeverAtlas.Farming.Places.Saving;
using ForeverAtlas.Goals.Tree;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes.Undoing;

namespace ForeverAtlas.Farming.Places.History;

static class PlaceNoteUndo
{
    /// <summary>
    /// Decides the undo of a place note change that is available: the note is removed when the change added it,
    /// otherwise it is returned to its earlier details and save time. It is refused when the workspace is not active,
    /// the note is no longer as the change left it, the workspace is full, or the earlier note would newly attach to a
    /// goal the workspace no longer has.
    /// </summary>
    /// <param name="workspaceIsActive">Whether the workspace of the command is still there.</param>
    /// <param name="change">The change to undo.</param>
    /// <param name="notes">The notes of the workspace now.</param>
    /// <param name="goals">The goals of the workspace now.</param>
    /// <returns>The compensating event, or the refusal.</returns>
    internal static (object? Compensation, UndoProblem? Problem) Decide(bool workspaceIsActive, PlaceNoteEntry change, PlaceNoteBook? notes, GoalTree? goals)
    {
        if (!workspaceIsActive) return (null, UndoProblem.WorkspaceInactive);

        var current = notes?.Find(change.NoteId);
        if (current != change.After) return (null, UndoProblem.StateChanged);
        if (change.Before is not { } before) return (new PlaceNoteRemoved(change.NoteId), null);
        if (current is null && notes?.Notes.Length >= PlaceNoteBook.MaximumNotes) return (null, UndoProblem.PlaceNoteLimit);
        if (WouldAttachToMissingGoal(before, current, goals)) return (null, UndoProblem.PlaceNoteGoalGone);
        return (new PlaceNoteRestored(before.Id, before.Details, before.SavedAt), null);
    }

    // As when saving: keep an unchanged attachment, but do not newly attach to an absent goal.
    static bool WouldAttachToMissingGoal(PlaceNote before, PlaceNote? current, GoalTree? goals) =>
        before.Details.Attachment?.GoalId is { } goal && before.Details.Attachment != current?.Details.Attachment &&
        goals?.Goals.Any(candidate => candidate.Id.Value == goal) != true;
}

// Protocol-only protected reads of the undo plan, like those in UndoDependencies: the history, the notes and the goals of the workspace stream.
[Command, ProtocolOnly]
internal sealed record ReadUndoPlaceNoteHistory(WorkspaceId WorkspaceSource)
{
    public UndoSnapshot<PlaceNoteHistory> Handle([LookUpBy(nameof(WorkspaceSource))] PlaceNoteHistory? history) => UndoReadProtection.Snapshot(history);
}

[Command, ProtocolOnly]
internal sealed record ReadUndoPlaceNoteBook(WorkspaceId WorkspaceSource)
{
    public UndoSnapshot<PlaceNoteBook> Handle([LookUpBy(nameof(WorkspaceSource))] PlaceNoteBook? notes) => UndoReadProtection.Snapshot(notes);
}

[Command, ProtocolOnly]
internal sealed record ReadUndoPlaceNoteGoals(WorkspaceId WorkspaceSource)
{
    public UndoSnapshot<GoalTree> Handle([LookUpBy(nameof(WorkspaceSource))] GoalTree? goals) => UndoReadProtection.Snapshot(goals);
}
