using System.Text.Json;
using Cratis.Arc.Commands;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Exporting;

namespace ForeverAtlas.Specs.Workspaces.Workspace.Import.for_BackupCaptureContext;

public class when_sections_share_a_capture_run : Specification
{
    int _reads;
    int _first;
    int _second;
    ExportOverLimit[] _limits = [];

    async Task Because()
    {
        var context = new BackupCaptureContext(WorkspaceId.New(), [], new HashSet<Guid>(), BackupAudience.PrivateExport, false, JsonSerializerOptions.Web);
        Task<int> Load(CancellationToken token) => Task.FromResult(Interlocked.Increment(ref _reads));
        _first = await context.Shared("sessions", Load, TestContext.Current.CancellationToken);
        _second = await context.Shared("sessions", Load, TestContext.Current.CancellationToken);
        _limits = [.. new Section().OverLimits(null, context)];
    }

    [Fact] public void should_read_the_source_once() => _reads.ShouldEqual(1);
    [Fact] public void should_hand_the_same_read_to_both_sections() => _second.ShouldEqual(_first);
    [Fact] public void should_report_a_limit_that_does_not_depend_on_a_written_value() => _limits.Single().Section.ShouldEqual("fixture");

    sealed class Section : IWorkspaceBackupSection
    {
        public string Name => "fixture";
        public int MaximumEntries => 1;
        public IReadOnlyList<string> DependsOn => [];
        public IReadOnlyList<BackupMergeGroup> MergeGroups => [];
        public WorkspaceBackupPosition Position => new(1, -1, NotMerged: 10);
        public Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken) => Task.FromResult<JsonElement?>(null);
        public string? Validate(JsonElement value, BackupValidationPhase phase) => null;
        public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side) => [];
        public JsonElement Merge(IEnumerable<BackupEntry> selected) => JsonSerializer.SerializeToElement(Array.Empty<int>());
        public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context) => new([], 0, string.Empty);
        public Task<Cratis.Arc.Validation.ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
            JsonElement? previewedLive, Cratis.Arc.Commands.ICommandPipeline pipeline, CancellationToken cancellationToken) => Task.FromResult<Cratis.Arc.Validation.ValidationResult?>(null);

        public IEnumerable<ExportOverLimit> OverLimits(JsonElement? captured, BackupCaptureContext context) => [new ExportOverLimit("fixture", 2, 1)];
    }
}
