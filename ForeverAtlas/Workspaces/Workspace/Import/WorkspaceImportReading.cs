namespace ForeverAtlas.Workspaces.Workspace.Import;

internal sealed record WorkspaceImportDestination(WorkspaceName Name, WorkspaceContents? Existing = null, FarmSessionBackupKeys? FarmSessions = null);

static class WorkspaceImportReading
{
    // The preview has no name yet; the name is not part of what the preview reports.
    internal static readonly WorkspaceName PreviewName = "Imported workspace";

    internal static WorkspaceImportState StateOf(WorkspaceContents? existing) => existing switch
    {
        null => WorkspaceImportState.NotImported,
        { IsDeleted: true } => WorkspaceImportState.ImportedThenDeleted,
        _ => WorkspaceImportState.AlreadyImported
    };
}
