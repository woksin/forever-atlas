using System.Text.Json;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Exporting;
using ForeverAtlas.Workspaces.Workspace.Import;
using ForeverAtlas.Workspaces.Workspace.Import.Merging;

namespace ForeverAtlas.Specs.Workspaces.Workspace.Import.Merging.for_MergeWorkspaceExport;

public class when_sections_are_admitted_in_their_own_order : Specification
{
    readonly List<(string Name, string? Live)> _calls = [];

    void Establish()
    {
        var workspace = WorkspaceId.New();
        // Compare order is middle, late, early; admission order is early, middle, late. Discovery order is late, early, middle.
        var late = new FixtureSection("fixtureLate", compare: 700, admission: 60, _calls);
        var early = new FixtureSection("fixtureEarly", compare: 710, admission: 5, _calls);
        var middle = new FixtureSection("fixtureMiddle", compare: 690, admission: 20, _calls);
        var live = new WorkspaceExport(2, false, []);
        live.FeatureSections.Add(middle.Name, JsonSerializer.SerializeToElement(new[] { 7 }));
        var document = new WorkspaceImportDocument(new WorkspaceExport(2, false, []), [], "fixture-fingerprint") { Translators = [late, early, middle] };
        var contents = new WorkspaceContents(workspace, false, [], []);
        var merge = new WorkspaceMerge(workspace, document, live, contents, null, null, new JsonSerializerOptions(JsonSerializerDefaults.Web),
            FarmSessionBackupKeys.Empty, new Dictionary<CharacterId, string?>());
        _preparation = new(new WorkspaceMergePlan([], [], [], []), merge, contents);
        _command = new(workspace, string.Empty, []);
    }

    MergeWorkspaceExport.MergePreparation _preparation = null!;
    MergeWorkspaceExport _command = null!;

    async Task Because() => await _command.Handle(_preparation, Substitute.For<ICommandPipeline>(), TestContext.Current.CancellationToken);

    [Fact]
    public void should_admit_by_admission_position_not_compare_or_discovery_order() =>
        _calls.Select(call => call.Name).ShouldEqual(["fixtureEarly", "fixtureMiddle", "fixtureLate"]);

    [Fact]
    public void should_hand_each_section_the_live_value_the_comparison_read() =>
        _calls.Select(call => call.Live).ShouldEqual([null, "[7]", null]);

    sealed class FixtureSection(string name, int compare, int admission, List<(string Name, string? Live)> calls) : IWorkspaceBackupSection
    {
        public string Name => name;
        public int MaximumEntries => 100;
        public IReadOnlyList<string> DependsOn => [];
        public WorkspaceBackupPosition Position => new(Restore: 700, Compare: compare, Admission: admission);

        public Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
            JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken)
        {
            calls.Add((name, previewedLive?.GetRawText()));
            return Task.FromResult<ValidationResult?>(null);
        }

        public Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken) => Task.FromResult<JsonElement?>(null);
        public string? Validate(JsonElement value, BackupValidationPhase phase) => null;
        public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side) => [];
        public JsonElement Merge(IEnumerable<BackupEntry> selected) => JsonSerializer.SerializeToElement(Array.Empty<int>());
        public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context) => new([], 0, string.Empty);
    }
}
