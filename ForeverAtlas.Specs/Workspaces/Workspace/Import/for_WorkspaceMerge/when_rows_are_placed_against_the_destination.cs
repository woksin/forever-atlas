using System.Text.Json;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Identity;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Exporting;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Specs.Workspaces.Workspace.Import.for_WorkspaceMerge;

/// <summary>A section declares how its rows are placed: by key with repeats shadowed, or by the character each row lands on, skipping or keeping
/// the rows of a character the workspace linked into another.</summary>
public class when_rows_are_placed_against_the_destination : Specification
{
    static readonly Guid FileCharacter = new("0c0c0c0c-0000-4000-8000-000000000001");
    static readonly AccountAlias Alias = new("placement-account");
    static readonly SourceCharacterKey Key = new("placement-key");

    WorkspaceMergeSection _keyedRepeats = null!;
    WorkspaceMergeSection _landed = null!;
    WorkspaceMergeSection _landedKeepRouted = null!;

    void Establish()
    {
        _keyedRepeats = Read(new BackupMergeGroup("placed", BackupMergeGroupKind.Entries) { Placement = BackupRowPlacement.Keyed, ShadowRepeats = true },
            [new(null, "same", "content", default), new(null, "same", "content", default)]);
        _landed = Read(new BackupMergeGroup("placed", BackupMergeGroupKind.Entries) { Placement = BackupRowPlacement.Landed },
            [new(FileCharacter, "row", "content", default)], routed: true);
        _landedKeepRouted = Read(new BackupMergeGroup("placed", BackupMergeGroupKind.Entries) { Placement = BackupRowPlacement.LandedKeepRouted },
            [new(FileCharacter, "row", "content", default)], routed: true);
    }

    [Fact] public void should_take_the_first_of_two_identical_keyed_rows_as_new() => _keyedRepeats.New.ShouldEqual(1);
    [Fact] public void should_show_the_repeat_as_differing() => _keyedRepeats.Conflicting.ShouldEqual(1);
    [Fact] public void should_show_a_routed_row_as_differing_when_routed_rows_are_skipped() => (_landed.New, _landed.Conflicting).ShouldEqual((0, 1));
    [Fact] public void should_take_a_routed_row_as_new_when_routed_rows_are_kept() => (_landedKeepRouted.New, _landedKeepRouted.Conflicting).ShouldEqual((1, 0));

    static WorkspaceMergeSection Read(BackupMergeGroup group, BackupEntry[] rows, bool routed = false)
    {
        var workspace = WorkspaceId.New();
        var section = new FixtureSection(group, rows);
        var incoming = new WorkspaceExport(2, false, [], CharacterIdentities: [new(FileCharacter, Alias, Key)]);
        incoming.FeatureSections.Add(section.Name, JsonSerializer.SerializeToElement(new[] { 1 }));
        var live = new WorkspaceExport(2, false, []);
        var routes = routed ? new[] { new CharacterIdentityRoute(CharacterId.For(workspace, Alias, Key).Value, Guid.NewGuid()) } : null;
        var document = new WorkspaceImportDocument(incoming, [], "placement-fingerprint") { Translators = [section] };
        var merge = new WorkspaceMerge(workspace, document, live, new WorkspaceContents(workspace, false, [], [], IdentityRoutes: routes), null, null,
            new JsonSerializerOptions(JsonSerializerDefaults.Web), FarmSessionBackupKeys.Empty, new Dictionary<CharacterId, string?>());
        return merge.Read(new Dictionary<string, WorkspaceMergeChoice>(), null).Sections.Single(row => row.Section == group.Name);
    }

    sealed class FixtureSection(BackupMergeGroup group, BackupEntry[] rows) : IWorkspaceBackupSection
    {
        public string Name => "placed";
        public int MaximumEntries => 100;
        public IReadOnlyList<string> DependsOn => [];
        public WorkspaceBackupPosition Position => new(Restore: 700, Compare: 700);
        public IReadOnlyList<BackupMergeGroup> MergeGroups => [group];
        public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side) => value.GetArrayLength() > 0 ? rows : [];
        public Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken) => Task.FromResult<JsonElement?>(null);
        public string? Validate(JsonElement value, BackupValidationPhase phase) => null;
        public JsonElement Merge(IEnumerable<BackupEntry> selected) => JsonSerializer.SerializeToElement(selected.Select(row => row.Key));
        public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context) => new([], 0, string.Empty);

        public Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
            JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken) => Task.FromResult<ValidationResult?>(null);
    }
}
