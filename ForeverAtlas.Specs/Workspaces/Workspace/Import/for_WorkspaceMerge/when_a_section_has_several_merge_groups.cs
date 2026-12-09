using System.Text.Json;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Exporting;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Specs.Workspaces.Workspace.Import.for_WorkspaceMerge;

public class when_a_section_has_several_merge_groups : Specification
{
    const string Capped = "fixtureCapped";
    const string Blocked = "fixtureBlocked";
    const string Open = "fixtureOpen";

    WorkspaceMergeReading _preview = null!;

    void Establish()
    {
        var workspace = WorkspaceId.New();
        var section = new FixtureSection();
        var incoming = new WorkspaceExport(2, false, []);
        incoming.FeatureSections.Add(section.Name, Rows((Capped, "c1", 2), (Capped, "c2", 2), (Blocked, "b1", 1), (Open, "o1", 1)));
        var live = new WorkspaceExport(2, false, []);
        live.FeatureSections.Add(section.Name, Rows((Capped, "c0", 1), (Open, "o0", 1)));
        var document = new WorkspaceImportDocument(incoming, [], "fixture-fingerprint") { Translators = [section] };
        var merge = new WorkspaceMerge(workspace, document, live, new WorkspaceContents(workspace, false, [], []), null, null,
            new JsonSerializerOptions(JsonSerializerDefaults.Web), FarmSessionBackupKeys.Empty, new Dictionary<CharacterId, string?>());
        _preview = merge.Read(new Dictionary<string, WorkspaceMergeChoice>(), null);
    }

    [Fact]
    public void should_compare_each_group_as_its_own_row() =>
        _preview.Sections.Select(row => row.Section).ShouldEqual([Capped, Blocked, Open]);

    // The capped group holds one unit and would take four more: three rows at most, but five units against a cap of three.
    [Fact]
    public void should_leave_the_over_limit_group_skip_only() =>
        _preview.Sections.Single(row => row.Section == Capped).OverLimit.ShouldBeTrue();

    [Fact]
    public void should_count_capacity_in_units_not_rows() =>
        _preview.Sections.Single(row => row.Section == Capped).Limit.ShouldEqual(3);

    [Fact]
    public void should_block_only_the_group_the_section_blocks() =>
        _preview.Sections.Where(row => row.Blocked).Select(row => row.Section).ShouldEqual([Blocked]);

    [Fact]
    public void should_leave_a_group_inside_its_cap_open() =>
        _preview.Sections.Single(row => row.Section == Open).OverLimit.ShouldBeFalse();

    static JsonElement Rows(params (string Group, string Key, int Units)[] rows) =>
        JsonSerializer.SerializeToElement(rows.Select(row => new { group = row.Group, key = row.Key, units = row.Units }));

    sealed class FixtureSection : IWorkspaceBackupSection
    {
        public string Name => "fixtureSection";
        public int MaximumEntries => 100;
        public IReadOnlyList<string> DependsOn => [];
        public WorkspaceBackupPosition Position => new(Restore: 700, Compare: 700);
        public IReadOnlyList<BackupMergeGroup> MergeGroups =>
        [
            new(Capped, BackupMergeGroupKind.Entries, Cap: 3), new(Blocked, BackupMergeGroupKind.Entries, Cap: 10), new(Open, BackupMergeGroupKind.Entries, Cap: 10)
        ];

        public bool IsBlocked(string group, BackupPreviewSide side) => group == Blocked;

        public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side) => [.. value.EnumerateArray().Select(item =>
        {
            var key = item.GetProperty("key").GetString()!;
            return new BackupEntry(null, key, key, item, item.GetProperty("group").GetString(), item.GetProperty("units").GetInt32());
        })];

        public Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken) => Task.FromResult<JsonElement?>(null);
        public string? Validate(JsonElement value, BackupValidationPhase phase) => null;
        public JsonElement Merge(IEnumerable<BackupEntry> selected) => JsonSerializer.SerializeToElement(selected.Select(row => row.Value));
        public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context) => new([], 0, string.Empty);

        public Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
            JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken) => Task.FromResult<ValidationResult?>(null);
    }
}
