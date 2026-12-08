using System.Text.Json;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.DependencyInjection;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Market.Deals.Excluding;
using ForeverAtlas.Market.Deals.Setting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Market.Deals.Preferences.Backup;

/// <summary>The deal thresholds and excluded items as set. Thresholds are one merge row keyed "thresholds"; every excluded item is a row of its own.</summary>
[Scoped]
public sealed class DealPreferencesSection(IReadModels models) : IWorkspaceBackupSection
{
    const string Invalid = "is not something Forever Atlas would have exported, so nothing was imported.";
    const string ThresholdsKey = "thresholds";

    public string Name => WorkspaceImportSections.DealPreferences;

    public int MaximumEntries => DealPreferences.MaximumExcludedItems;

    public IReadOnlyList<string> DependsOn => [];

    public WorkspaceBackupPosition Position => WorkspaceBackupLegacy.Of(Name);

    // The two legacy cap rows, each at its legacy place in the cap order.
    public IReadOnlyList<BackupCapRule> CapRules =>
    [
        new([Name, "excludedItemIds"], DealPreferences.MaximumExcludedItems, WorkspaceBackupLegacy.CapOrder("dealPreferences", "excludedItemIds")),
        new([Name, "thresholds", "kinds"], WorkspaceImportLimits.MaxDealKinds, WorkspaceBackupLegacy.CapOrder("dealPreferences", "thresholds", "kinds"))
    ];

    public IReadOnlyList<BackupMergeGroup> MergeGroups => [new(Name, BackupMergeGroupKind.Settings, DealPreferences.MaximumExcludedItems + 1)];

    // No raw shape or typed check existed: a malformed value is the unreadable-file refusal of the binding.
    public string? Validate(JsonElement value, BackupValidationPhase phase) => null;

    public void Bind(JsonElement value, JsonSerializerOptions json) => Read(value, json);

    public async Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken)
    {
        var preferences = await models.GetInstanceById<DealPreferences>(DealPreferencesId.For(context.Workspace).Value).WaitAsync(cancellationToken);
        return preferences is null ? null : JsonSerializer.SerializeToElement(new DealPreferencesExport(preferences.Thresholds, preferences.ExcludedItemIds), context.Json);
    }

    public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side)
    {
        if (Read(value, side.Json) is not { } preferences) return [];
        var rows = new List<BackupEntry>();
        if (preferences.Thresholds is { } thresholds)
        {
            var element = JsonSerializer.SerializeToElement(thresholds, side.Json);
            rows.Add(new(null, ThresholdsKey, Serialized(thresholds, side), element));
        }

        foreach (var itemId in preferences.ExcludedItemIds ?? [])
            rows.Add(new(null, Serialized(itemId, side), Serialized(itemId, side), JsonSerializer.SerializeToElement(itemId)));
        return [.. rows];
    }

    // The thresholds are left out when the player kept the workspace's own; the file's still validate in the restore.
    public JsonElement Merge(IEnumerable<BackupEntry> selected)
    {
        var rows = selected.ToArray();
        var merged = new Dictionary<string, object?>();
        if (rows.FirstOrDefault(row => row.Key == ThresholdsKey) is { } thresholds) merged["thresholds"] = thresholds.Value;
        merged["excludedItemIds"] = rows.Where(row => row.Key != ThresholdsKey).Select(row => row.Value.GetInt32()).ToArray();
        return JsonSerializer.SerializeToElement(merged, JsonSerializerOptions.Web);
    }

    public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context)
    {
        var preferences = Read(value, context.Json);
        // A merge that only adds excluded items leaves the workspace's thresholds as they are; the file's own are still checked.
        var fileThresholds = context.IsMerge && preferences is { Thresholds: null } && context.Merge?.File(Name) is { } file ? Read(file, context.Json)?.Thresholds : null;
        var kept = fileThresholds is not null;
        var thresholds = kept ? fileThresholds : preferences?.Thresholds;
        if (preferences is not { ExcludedItemIds: { Length: <= DealPreferences.MaximumExcludedItems } excluded } || thresholds is not { Kinds: not null } ||
            excluded.Any(itemId => itemId <= 0) || excluded.Distinct().Count() != excluded.Length)
            return Refused($"The deal preferences section {Invalid}");
        var set = new SetDealThresholds(context.Workspace, thresholds.BelowTypicalPercent, thresholds.MaxScanAgeHours, thresholds.ShowStale,
            thresholds.MinimumHistorySamples, thresholds.MinimumConfidence, thresholds.MinimumProfitCopper, thresholds.Kinds.Select(kind => new DealKind(kind)).ToArray());
        if (!new SetDealThresholdsValidator().Validate(set).IsValid) return Refused($"The deal preferences section {Invalid}");
        var id = DealPreferencesId.For(context.Workspace);
        var events = new List<EventForEventSourceId>();
        if (!kept) events.Add(set.Handle(id));
        events.AddRange(excluded.Select(itemId => new SetDealItemExclusion(context.Workspace, itemId, true).Handle(id)));
        // The thresholds count as an entry also when the workspace keeps its own, as the legacy row did.
        return new(events, 0, string.Empty) { Summaries = [new(Name, 1 + excluded.Length, 0)] };
    }

    public Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
        JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken) => Task.FromResult<ValidationResult?>(null);

    static BackupSectionPlan Refused(string text) => new([], 0, string.Empty) { Refusal = text };

    static string Serialized(object value, BackupPreviewSide side) => JsonSerializer.Serialize(value, value.GetType(), side.Json);

    // The file's reader binds names without regard to case.
    static DealPreferencesExport? Read(JsonElement value, JsonSerializerOptions json) =>
        value.Deserialize<DealPreferencesExport>(new JsonSerializerOptions(json) { PropertyNameCaseInsensitive = true });
}
