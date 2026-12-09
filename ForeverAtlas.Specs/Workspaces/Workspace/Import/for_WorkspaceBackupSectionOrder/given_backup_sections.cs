using System.Text.Json;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Specs.Workspaces.Workspace.Import.for_WorkspaceBackupSectionOrder;

static class BackupSections
{
    internal static readonly string[] Central = ["dropTargets", "accountExports", "farmRoutes", "farmSessions", "journalNotes"];

    internal static CatalogSection Section(string name, WorkspaceBackupPosition position, params string[] dependencies) =>
        new(name, position, dependencies)
        {
            MergeGroups = position.NotMerged >= 0 || WorkspaceBackupLegacy.CentralComparisons.Contains(name, StringComparer.OrdinalIgnoreCase)
                ? []
                : [new(name, BackupMergeGroupKind.Entries)]
        };

    internal sealed record CatalogSection(string Name, WorkspaceBackupPosition Position, IReadOnlyList<string> DependsOn) : IWorkspaceBackupSection
    {
        public IReadOnlyList<BackupMergeGroup> MergeGroups { get; set; } = [new(Name, BackupMergeGroupKind.Entries)];
        public int MaximumEntries => 1;
        public Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken) => throw new NotSupportedException();
        public string? Validate(JsonElement value, BackupValidationPhase phase) => throw new NotSupportedException();
        public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side) => throw new NotSupportedException();
        public JsonElement Merge(IEnumerable<BackupEntry> selected) => throw new NotSupportedException();
        public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context) => throw new NotSupportedException();
        public Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
            JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken) => throw new NotSupportedException();
    }
}
