using System.Text.Json;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Exporting;

namespace ForeverAtlas.Specs.Workspaces.Workspace.Import.for_WorkspaceExportReader;

public class when_a_stored_backup_is_checked_against_the_limits : Specification
{
    ExportOverLimit[] _stored = [];
    ExportOverLimit[] _download = [];

    async Task Because()
    {
        var section = new StoredOnlySection();
        var stored = new BackupCaptureContext(WorkspaceId.New(), [], new HashSet<Guid>(), BackupAudience.StoredBackup, false, BackupJson.Options);
        var download = new BackupCaptureContext(WorkspaceId.New(), [], new HashSet<Guid>(), BackupAudience.PrivateExport, false, BackupJson.Options);
        _stored = await WorkspaceExportReader.SectionLimits([section], stored, TestContext.Current.CancellationToken);
        _download = await WorkspaceExportReader.SectionLimits([section], download, TestContext.Current.CancellationToken);
    }

    [Fact] public void should_report_what_only_a_stored_backup_carries() => _stored.Single().Section.ShouldEqual("storedOnly");
    [Fact] public void should_not_report_it_for_a_download() => _download.Length.ShouldEqual(0);

    sealed class StoredOnlySection : IWorkspaceBackupSection
    {
        public string Name => "storedOnly";
        public int MaximumEntries => 1;
        public IReadOnlyList<string> DependsOn => [];
        public WorkspaceBackupPosition Position => new(700, 700);
        public Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken) =>
            Task.FromResult<JsonElement?>(context.Audience == BackupAudience.StoredBackup ? JsonSerializer.SerializeToElement(new[] { 1, 2 }) : null);
        public string? Validate(JsonElement value, BackupValidationPhase phase) => throw new NotSupportedException();
        public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side) => throw new NotSupportedException();
        public JsonElement Merge(IEnumerable<BackupEntry> selected) => throw new NotSupportedException();
        public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context) => throw new NotSupportedException();
        public Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
            JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken) => throw new NotSupportedException();
    }
}
