namespace ForeverAtlas.Workspaces.Changes.History;

/// <summary>
/// How much Recent changes keeps and how long a change can be undone. A slice's history read model retains by these
/// limits, so the list and undo see what the journals always kept. The values are those of the legacy journals.
/// </summary>
public static class RecentChangeLimits
{
    /// <summary>Entries kept per stream in the stream lane. An entry is only pushed out by newer entries of the same stream.</summary>
    public const int MaximumStreamEntries = 10;

    /// <summary>Entries kept in the workspace lane, shared by every change of the workspace journal.</summary>
    public const int MaximumWorkspaceEntries = 50;

    /// <summary>How long after it was made a change can be undone.</summary>
    public static readonly TimeSpan UndoWindow = TimeSpan.FromDays(7);
}
