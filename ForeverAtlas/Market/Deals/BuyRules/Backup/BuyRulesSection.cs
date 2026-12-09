using System.Text.Json;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.DependencyInjection;
using ForeverAtlas.Market.Deals.BuyRules.Setting;
using ForeverAtlas.Market.Deals.Preferences;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Market.Deals.BuyRules.Backup;

/// <summary>
/// The player-authored deal watch buy rules. Legacy: capture <c>Exporting.cs</c> (<c>BuyRules</c>), restore <c>WorkspaceImportPlan.AddBuyRules</c>
/// (step 90), compare <c>WorkspaceMerge</c> (<c>Rows</c> keyed by scope, one setting row per rule).
/// </summary>
[Scoped]
public sealed class BuyRulesSection(IReadModels models) : IWorkspaceBackupSection
{
    public string Name => WorkspaceImportSections.BuyRules;

    public int MaximumEntries => BuyRule.MaximumRules;

    public IReadOnlyList<string> DependsOn => [];

    // Restore 90, compare 120; no admission, raw shape or typed check existed.
    public WorkspaceBackupPosition Position => WorkspaceBackupLegacy.Of(Name);

    public IReadOnlyList<BackupCapRule> CapRules => [new([Name], BuyRule.MaximumRules, WorkspaceBackupLegacy.CapOrder("buyRules"))];

    // Rows are matched by scope alone; the player keeps the current rule or skips.
    public IReadOnlyList<BackupMergeGroup> MergeGroups =>
        [new(Name, BackupMergeGroupKind.Settings, BuyRule.MaximumRules) { Placement = BackupRowPlacement.Keyed }];

    public async Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken)
    {
        var settings = await models.GetInstanceById<BuyRuleSettings>(DealPreferencesId.For(context.Workspace).Value).WaitAsync(cancellationToken);
        return settings?.Rules is { Length: > 0 } rules ? JsonSerializer.SerializeToElement(rules, context.Json) : null;
    }

    public string? Validate(JsonElement value, BackupValidationPhase phase) => null;

    // The legacy deserialization of the file; a value that does not bind refuses the file as unreadable.
    public void Bind(JsonElement value, JsonSerializerOptions json) => Read(value, json);

    public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side) =>
        [.. (Read(value, side.Json) ?? []).Where(rule => rule is not null).Select(rule => new BackupEntry(
            null, rule.Scope.Key("buy"), JsonSerializer.Serialize(rule, side.Json), JsonSerializer.SerializeToElement(rule, side.Json)))];

    public JsonElement Merge(IEnumerable<BackupEntry> selected) => JsonSerializer.SerializeToElement(selected.Select(row => row.Value));

    public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context)
    {
        if (Read(value, context.Json) is not { Length: > 0 } rules) return new([], 0, string.Empty) { Summaries = [] };
        if (rules.Length > BuyRule.MaximumRules || rules.Any(rule => rule is not { IsValid: true }) ||
            rules.Select(rule => rule.Scope).Distinct().Count() != rules.Length)
            return new([], 0, string.Empty) { Refusal = "The file has invalid or duplicate deal watch buy rules." };

        var id = DealPreferencesId.For(context.Workspace);
        return new([.. rules.Select(rule => new EventForEventSourceId(id, new AuctionBuyRuleSet(rule)))], 0, string.Empty)
        {
            Summaries = [new(Name, rules.Length, 0)]
        };
    }

    public Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
        JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken) => Task.FromResult<ValidationResult?>(null);

    // The file's reader binds names without regard to case.
    static BuyRule[]? Read(JsonElement value, JsonSerializerOptions json) =>
        value.Deserialize<BuyRule[]>(new JsonSerializerOptions(json) { PropertyNameCaseInsensitive = true });
}
