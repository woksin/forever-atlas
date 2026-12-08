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

public class when_a_section_reads_what_the_merge_compared : Specification
{
    static readonly object Preloaded = new();

    Fixture _section = null!;
    Fixture _late = null!;
    Fixture _early = null!;
    WorkspaceMerge _merge = null!;
    WorkspaceMergePlan? _plan;

    void Establish()
    {
        var workspace = WorkspaceId.New();
        _section = new Fixture("fixtureSection", new(Restore: 700, Compare: 700));
        _late = new Fixture("fixtureLate", new(Restore: 710, Compare: -1, NotMerged: 30), []);
        _early = new Fixture("fixtureEarly", new(Restore: 720, Compare: -1, NotMerged: 20), []);
        var incoming = new WorkspaceExport(2, false, []);
        incoming.FeatureSections.Add(_section.Name, Rows("new", "same"));
        incoming.FeatureSections.Add(_late.Name, Rows("a"));
        incoming.FeatureSections.Add(_early.Name, Rows("a"));
        var live = new WorkspaceExport(2, false, []);
        live.FeatureSections.Add(_section.Name, Rows("same"));
        var document = new WorkspaceImportDocument(incoming, [], "fixture-fingerprint") { Translators = BackupOwnerCatalog.With([_section, _late, _early]), Json = BackupJson.Options };
        _merge = new WorkspaceMerge(workspace, document, live, new WorkspaceContents(workspace, false, [], []), null, null,
            BackupJson.Options, FarmSessionBackupKeys.Empty, new Dictionary<CharacterId, string?>(),
            preloads: new Dictionary<string, object?> { [_section.Name] = Preloaded });
    }

    string? _refusal;

    void Because()
    {
        _merge.Read(new Dictionary<string, WorkspaceMergeChoice>(), null);
        _plan = _merge.Plan(new Dictionary<string, WorkspaceMergeChoice> { [_section.Name] = WorkspaceMergeChoice.AddNew }, null, out _refusal);
    }

    [Fact] public void should_hand_the_preload_to_the_preview() => _section.PreviewDestination.ShouldEqual(Preloaded);

    [Fact] public void should_show_the_restore_each_incoming_row_with_the_destination_row_it_matched() =>
        _section.Matched.Select(match => (match.Incoming.Key, match.Live?.Key, match.State))
            .ShouldEqualInOrder(("new", null, BackupMatchState.New), ("same", "same", BackupMatchState.Identical));

    [Fact] public void should_show_the_restore_only_the_rows_the_player_took() => _section.Taken!.Select(row => row.Key).ShouldEqualInOrder("new");

    [Fact] public void should_report_the_sections_a_merge_does_not_take_in_their_slot_order()
    {
        _refusal.ShouldBeNull();
        _plan!.NotMergedSections.ShouldEqualInOrder("fixtureEarly", "fixtureLate");
    }

    static JsonElement Rows(params string[] keys) => JsonSerializer.SerializeToElement(keys.Select(key => new { key }));

    sealed record FixtureRestored;

    sealed class Fixture(string name, WorkspaceBackupPosition position, IReadOnlyList<BackupMergeGroup>? groups = null) : IWorkspaceBackupSection
    {
        public object? PreviewDestination { get; private set; }
        public IReadOnlyList<BackupMatch> Matched { get; private set; } = [];
        public IReadOnlyList<BackupEntry>? Taken { get; private set; }

        public string Name => name;
        public int MaximumEntries => 100;
        public IReadOnlyList<string> DependsOn => [];
        public WorkspaceBackupPosition Position => position;
        public IReadOnlyList<BackupMergeGroup> MergeGroups => groups ?? [new(name, BackupMergeGroupKind.Entries)];

        public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side)
        {
            PreviewDestination = side.Destination;
            return [.. value.EnumerateArray().Select(item =>
            {
                var key = item.GetProperty("key").GetString()!;
                return new BackupEntry(null, key, key, item);
            })];
        }

        public Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken) => Task.FromResult<JsonElement?>(null);
        public string? Validate(JsonElement value, BackupValidationPhase phase) => null;
        public JsonElement Merge(IEnumerable<BackupEntry> selected) => JsonSerializer.SerializeToElement(selected.Select(row => row.Value));

        public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context)
        {
            Matched = context.Merge?.Matches(name) ?? [];
            Taken = context.Merge?.Taken(name);
            return new([new(context.Workspace, new FixtureRestored())], 0, string.Empty);
        }

        public Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
            JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken) => Task.FromResult<ValidationResult?>(null);
    }
}
