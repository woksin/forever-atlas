namespace ForeverAtlas.Workspaces.Workspace.Import;

/// <summary>Whether a file can still be imported.</summary>
public enum WorkspaceImportState
{
    /// <summary>The file has not been imported; confirming creates its workspace.</summary>
    NotImported = 0,

    /// <summary>The file was imported before and its workspace is still there. Nothing more is recorded.</summary>
    AlreadyImported = 1,

    /// <summary>The file was imported before and its workspace was deleted since. A deleted workspace is not brought back.</summary>
    ImportedThenDeleted = 2
}
