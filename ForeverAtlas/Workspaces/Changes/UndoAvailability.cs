namespace ForeverAtlas.Workspaces.Changes;

/// <summary>Whether a recent change can be undone now, and if not, why.</summary>
public enum UndoAvailability
{
    Available = 1,

    /// <summary>The change was already undone.</summary>
    Undone = 2,

    /// <summary>A later change was made to a goal or wanted item this change involves; that one has to be undone first.</summary>
    Superseded = 3,

    /// <summary>This kind of change has no exact inverse, or the entry is itself the result of an undo.</summary>
    NotSupported = 4,

    /// <summary>The change is older than the undo window.</summary>
    Expired = 5,

    /// <summary>The goal or wanted item is no longer where the change left it.</summary>
    TargetGone = 6
}
