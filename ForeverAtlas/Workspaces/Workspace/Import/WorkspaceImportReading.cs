using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Workspaces.Workspace.Import;

internal sealed record WorkspaceImportDestination(WorkspaceName Name, WorkspaceContents? Existing = null,
    IReadOnlyDictionary<string, object?>? Preloads = null);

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

    // What the discovered sections the file carries read from the destination before the plan is built, by section name.
    internal static async Task<IReadOnlyDictionary<string, object?>> LoadPreloadsAsync(WorkspaceImportDocument document, WorkspaceId destination,
        CancellationToken cancellationToken)
    {
        var loaded = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
        var read = new BackupDestination(destination, false, BackupGuardedReads.None,
            name => document.Export.FeatureSections.TryGetValue(name, out var value) ? value : null, document.Fingerprint);
        foreach (var section in document.Translators ?? [])
        {
            if (!document.Export.FeatureSections.ContainsKey(section.Name)) continue;
            loaded[section.Name] = await section.LoadDestination(read, cancellationToken);
        }
        return loaded;
    }
}
