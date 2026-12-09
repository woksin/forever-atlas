using System.Text.Json;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Exporting;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Specs.Workspaces.Workspace.Import.for_WorkspaceMerge;

public class when_a_guarded_read_overlays_the_advisory_snapshot : Specification
{
    static readonly JsonElement Advisory = JsonSerializer.SerializeToElement("advisory");
    static readonly JsonElement Guarded = JsonSerializer.SerializeToElement("guarded");

    WorkspaceExport _live = null!;
    WorkspaceExport _overlaid = null!;

    void Establish()
    {
        _live = new WorkspaceExport(2, false, []);
        foreach (var name in new[] { "replaced", "removed", "untouched" }) _live.FeatureSections.Add(name, Advisory);
    }

    void Because() => _overlaid = WorkspaceMerge.Overlaid(_live,
        [Section("replaced", new BackupGuarded(Guarded)), Section("removed", new BackupGuarded(null)), Section("untouched", null)],
        BackupGuardedReads.None, BackupJson.Options);

    [Fact] public void should_replace_the_advisory_snapshot_with_the_guarded_value() => _overlaid.FeatureSections["replaced"].GetString().ShouldEqual("guarded");
    [Fact] public void should_remove_the_snapshot_when_the_guarded_read_holds_nothing() => _overlaid.FeatureSections.ContainsKey("removed").ShouldBeFalse();
    [Fact] public void should_keep_the_snapshot_of_a_section_that_presents_no_guarded_read() => _overlaid.FeatureSections["untouched"].GetString().ShouldEqual("advisory");
    [Fact] public void should_not_change_the_snapshot_it_was_given() => _live.FeatureSections["replaced"].GetString().ShouldEqual("advisory");

    static GuardedSection Section(string name, BackupGuarded? guarded) => new(name, guarded);

    sealed record GuardedSection(string Name, BackupGuarded? Value) : IWorkspaceBackupSection
    {
        public int MaximumEntries => 1;
        public IReadOnlyList<string> DependsOn => [];
        public WorkspaceBackupPosition Position => new(700, 700);
        public BackupGuarded? Guarded(BackupGuardedReads reads, JsonSerializerOptions json) => Value;
        public Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken) => throw new NotSupportedException();
        public string? Validate(JsonElement value, BackupValidationPhase phase) => throw new NotSupportedException();
        public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side) => throw new NotSupportedException();
        public JsonElement Merge(IEnumerable<BackupEntry> selected) => throw new NotSupportedException();
        public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context) => throw new NotSupportedException();
        public Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
            JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken) => throw new NotSupportedException();
    }
}
