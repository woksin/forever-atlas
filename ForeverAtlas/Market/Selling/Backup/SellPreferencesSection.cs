using System.Text.Json;
using System.Text.Json.Serialization;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.ReadModels;
using Cratis.DependencyInjection;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Market.Selling.Assumptions;
using ForeverAtlas.Market.Selling.Keeping;
using ForeverAtlas.Market.Selling.PostingRules;
using ForeverAtlas.Market.Selling.PostingRules.Setting;
using ForeverAtlas.Market.Selling.Preferences;
using ForeverAtlas.Market.Selling.Thresholds;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Exporting;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Market.Selling.Backup;

/// <summary>The sell thresholds the player changed from the defaults, as the backup file holds them. A copy of the central export row.</summary>
internal sealed record SellThresholdBackup(int MaxAgeHours, string MinimumConfidence, bool IncludeFixture);

/// <summary>The sell thresholds, auction assumptions, keep items and posting rules as the backup file holds them. A copy of the central export row.</summary>
internal sealed record SellPreferencesBackup(SellThresholdBackup? Thresholds, int[] KeepItemIds,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] AuctionFeeAssumptions? AuctionAssumptions = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] PostingRule[]? PostingRules = null)
{
    internal static SellPreferencesBackup? From(SellPreferences? preferences)
    {
        if (preferences is null) return null;
        var thresholds = preferences.Threshold == SellPreferences.Empty(preferences.Id).Threshold
            ? null : new SellThresholdBackup(preferences.Threshold.MaxAgeHours, preferences.Threshold.MinimumConfidence, preferences.Threshold.IncludeFixture);
        var rules = preferences.PostingRules is { Length: > 0 } authored
            ? authored.OrderBy(rule => rule.Scope.Key(), StringComparer.Ordinal).ToArray() : null;
        return thresholds is null && preferences.KeepItemIds.Length == 0 && preferences.AuctionAssumptions is null && rules is null
            ? null : new(thresholds, [.. preferences.KeepItemIds.Order()], preferences.AuctionAssumptions, rules);
    }
}

/// <summary>
/// The sell preferences, with the posting rules as a merge group of their own. Shadowed until the central step is released (legacy
/// <c>WorkspaceImportPreferences.AddSellPreferences</c>, the sell and posting rule rows of <c>WorkspaceMerge.ComparePreferences</c>
/// and <c>SellPreferencesExport</c>).
/// </summary>
[Scoped]
public sealed class SellPreferencesSection(IReadModels models) : IWorkspaceBackupSection
{
    const string Invalid = "is not something Forever Atlas would have exported, so nothing was imported.";
    const string ThresholdsKey = "thresholds";
    const string AssumptionsKey = "auction-assumptions";

    public string Name => WorkspaceImportSections.SellPreferences;

    public int MaximumEntries => WorkspaceImportLimits.MaxSellKeepItems;

    public IReadOnlyList<string> DependsOn => [];

    // Restore 200, compare 240.
    public WorkspaceBackupPosition Position => WorkspaceBackupLegacy.Of(Name);

    // Two nested legacy caps, each at its place in the cap order; the object itself has no cap.
    public IReadOnlyList<BackupCapRule> CapRules =>
    [
        new([Name, "keepItemIds"], WorkspaceImportLimits.MaxSellKeepItems, WorkspaceBackupLegacy.CapOrder("sellPreferences", "keepItemIds")),
        new([Name, "postingRules"], PostingRule.MaximumRules, WorkspaceBackupLegacy.CapOrder("sellPreferences", "postingRules"))
    ];

    // Thresholds, assumptions and every keep item are rows of the sell group (legacy cap keep + 2); the rules compare after it (250).
    public IReadOnlyList<BackupMergeGroup> MergeGroups =>
    [
        new(Name, BackupMergeGroupKind.Settings, WorkspaceImportLimits.MaxSellKeepItems + 2) { Placement = BackupRowPlacement.Keyed },
        new(WorkspaceImportSections.PostingRules, BackupMergeGroupKind.Settings, PostingRule.MaximumRules, 250) { Placement = BackupRowPlacement.Keyed }
    ];

    // The legacy export reported the keep items against the section and the rules against the posting rules.
    public IEnumerable<ExportOverLimit> OverLimits(JsonElement captured)
    {
        var sell = Read(captured, JsonSerializerOptions.Web);
        if (sell?.KeepItemIds is { Length: > WorkspaceImportLimits.MaxSellKeepItems } keep)
            yield return new(Name, keep.Length, WorkspaceImportLimits.MaxSellKeepItems);
        if (sell?.PostingRules is { Length: > PostingRule.MaximumRules } rules)
            yield return new(WorkspaceImportSections.PostingRules, rules.Length, PostingRule.MaximumRules);
    }

    // No raw shape or typed check existed: a malformed value is the unreadable-file refusal of the binding.
    public string? Validate(JsonElement value, BackupValidationPhase phase) => null;

    public void Bind(JsonElement value, JsonSerializerOptions json) => Read(value, json);

    public async Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken)
    {
        var sell = SellPreferencesBackup.From(await models.GetInstanceById<SellPreferences>(SellPreferencesId.For(context.Workspace).Value).WaitAsync(cancellationToken));
        return sell is null ? null : JsonSerializer.SerializeToElement(sell, context.Json);
    }

    public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side)
    {
        if (Read(value, side.Json) is not { } sell) return [];
        BackupEntry Row(string key, object content, string? group = null) =>
            new(null, key, JsonSerializer.Serialize(content, content.GetType(), side.Json), JsonSerializer.SerializeToElement(content, content.GetType(), side.Json), group);
        return
        [
            .. sell.Thresholds is { } thresholds ? new[] { Row(ThresholdsKey, thresholds) } : Array.Empty<BackupEntry>(),
            .. sell.AuctionAssumptions is { } assumptions ? new[] { Row(AssumptionsKey, assumptions) } : Array.Empty<BackupEntry>(),
            .. (sell.KeepItemIds ?? []).Select(itemId => new BackupEntry(null, JsonSerializer.Serialize(itemId, side.Json),
                JsonSerializer.Serialize(itemId, side.Json), JsonSerializer.SerializeToElement(itemId, side.Json))),
            .. (sell.PostingRules ?? []).Select(rule => Row(rule.Scope.Key(), rule, WorkspaceImportSections.PostingRules))
        ];
    }

    public JsonElement Merge(IEnumerable<BackupEntry> selected)
    {
        var rows = selected.ToArray();
        var rules = rows.Where(row => row.Group == WorkspaceImportSections.PostingRules).Select(row => Bound<PostingRule>(row.Value)).ToArray();
        var sell = rows.Where(row => row.Group is null).ToArray();
        // As the legacy draft: the sell entry stands whatever was taken, the rules only when some were.
        var merged = new SellPreferencesBackup(
            sell.FirstOrDefault(row => row.Key == ThresholdsKey) is { } thresholds ? Bound<SellThresholdBackup>(thresholds.Value) : null,
            [.. sell.Where(row => row.Value.ValueKind == JsonValueKind.Number).Select(row => row.Value.GetInt32())],
            sell.FirstOrDefault(row => row.Key == AssumptionsKey) is { } assumptions ? Bound<AuctionFeeAssumptions>(assumptions.Value) : null,
            rules.Length > 0 ? rules : null);
        return JsonSerializer.SerializeToElement(merged, JsonSerializerOptions.Web);
    }

    public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context)
    {
        BackupSectionPlan Refused(string text) => new([], 0, string.Empty) { Refusal = text };

        if (Read(value, context.Json) is not { } sell) return new([], 0, string.Empty) { Summaries = [] };
        var workspace = context.Workspace;
        var rules = sell.PostingRules ?? [];
        if (rules.Length > PostingRule.MaximumRules || rules.Any(rule => rule is not { IsValid: true }) ||
            rules.Select(rule => rule.Scope).Distinct().Count() != rules.Length) return Refused($"The auction posting rules {Invalid}");
        if (sell is not { KeepItemIds: { Length: <= WorkspaceImportLimits.MaxSellKeepItems } keep } || keep.Distinct().Count() != keep.Length ||
            (sell.Thresholds is null && sell.AuctionAssumptions is null && keep.Length == 0 && rules.Length == 0))
            return Refused($"The sell preferences section {Invalid}");
        var id = SellPreferencesId.For(workspace);
        var events = new List<EventForEventSourceId>();
        var restored = 0;
        if (sell.Thresholds is { } thresholds)
        {
            var set = new SetSellThresholds(workspace, thresholds.MaxAgeHours, thresholds.MinimumConfidence, thresholds.IncludeFixture);
            if (!new SetSellThresholdsValidator().Validate(set).IsValid) return Refused($"The sell thresholds {Invalid}");
            events.Add(set.Handle(id));
            restored++;
        }

        if (sell.AuctionAssumptions is { } assumptions)
        {
            var set = new SetAuctionFeeAssumptions(workspace, assumptions.CutBasisPoints, assumptions.DepositModel,
                assumptions.DepositBasisPoints, assumptions.FlatDepositCopper);
            if (!new SetAuctionFeeAssumptionsValidator().Validate(set).IsValid) return Refused($"The auction fee assumptions {Invalid}");
            events.Add(set.Handle(id));
            restored++;
        }

        var keepValidator = new SetSellKeepItemValidator();
        foreach (var itemId in keep.Order())
        {
            var set = new SetSellKeepItem(workspace, itemId, true);
            if (!keepValidator.Validate(set).IsValid) return Refused($"A sell keep item {Invalid}");
            events.Add(set.Handle(id));
            restored++;
        }

        foreach (var rule in rules) events.Add(new(id, new AuctionPostingRuleSet(rule)));

        // The legacy step counted rows, not events: one row for the sell entries and one for the posting rules, each only when it holds something.
        List<BackupSectionSummary> summaries = [];
        if (restored > 0) summaries.Add(new(Name, restored, 0));
        if (rules.Length > 0) summaries.Add(new(WorkspaceImportSections.PostingRules, rules.Length, 0));
        return new(events, 0, string.Empty) { Summaries = summaries };
    }

    public Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
        JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken) => Task.FromResult<ValidationResult?>(null);

    // The file's reader binds names without regard to case.
    static SellPreferencesBackup? Read(JsonElement value, JsonSerializerOptions json) =>
        value.Deserialize<SellPreferencesBackup>(new JsonSerializerOptions(json) { PropertyNameCaseInsensitive = true });

    static T Bound<T>(JsonElement value) =>
        value.Deserialize<T>(new JsonSerializerOptions(JsonSerializerOptions.Web) { PropertyNameCaseInsensitive = true })!;
}
