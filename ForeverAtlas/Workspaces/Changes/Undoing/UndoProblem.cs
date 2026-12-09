namespace ForeverAtlas.Workspaces.Changes.Undoing;

/// <summary>An undo refusal. New refusals carry a reason detail for the Recent changes UI to translate.</summary>
internal sealed record UndoProblem(string Message, string? Code = null)
{
    internal static readonly UndoProblem Superseded = new(
        "A later change was made to what this change involves. Undo the later change first.", "undoSuperseded");
    internal static readonly UndoProblem StateChanged = new("What this change involves is no longer where the change left it.", "undoStateChanged");
    internal static readonly UndoProblem WorkspaceInactive = new("Choose an active workspace.", "undoWorkspaceInactive");
    internal static readonly UndoProblem WorkspaceDemo = new("Choose an active, non-demo workspace.", "undoWorkspaceDemo");
    internal static readonly UndoProblem JournalNoteLimit = new("Remove a journal note first. The workspace has reached its journal note limit.", "undoJournalNoteLimit");
    internal static readonly UndoProblem PlaceNoteLimit = new("Remove a place note first. The workspace has reached its note limit.", "undoPlaceNoteLimit");
    internal static readonly UndoProblem PlaceNoteGoalGone = new("The place note's earlier goal is no longer in this workspace. Restore the goal first.", "undoPlaceNoteGoalGone");
    internal static readonly UndoProblem GdkpPriorMissing = new("The earlier GDKP entry could not be found.", "undoGdkpPriorMissing");
    internal static readonly UndoProblem GdkpOwnerGone = new("The earlier GDKP character is no longer active in this workspace. Restore the character first.", "undoGdkpOwnerGone");
}
