using System.Text.Json;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.DependencyInjection;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Market.Sources.Preferences.Backup;

/// <summary>The ranked price sources as the backup file holds them. A copy of the central export row.</summary>
internal sealed record PriceSourcePreferenceBackup(PriceSourceRule[] Sources);

/// <summary>The ranked price sources, kept or taken as one whole setting.</summary>
[Scoped]
public sealed class PriceSourcePreferencesSection(IReadModels models) : IWorkspaceBackupSection
{
    const string Invalid = "is not something Forever Atlas would have exported, so nothing was imported.";

    public string Name => WorkspaceImportSections.PriceSourcePreferences;

    public int MaximumEntries => WorkspaceImportLimits.MaxPriceSources;

    public IReadOnlyList<string> DependsOn => [];

    public WorkspaceBackupPosition Position => WorkspaceBackupLegacy.Of(Name);

    // The legacy cap row, at its legacy place in the cap order.
    public IReadOnlyList<BackupCapRule> CapRules =>
        [new([Name, "sources"], WorkspaceImportLimits.MaxPriceSources, WorkspaceBackupLegacy.CapOrder("priceSourcePreferences", "sources"))];

    public IReadOnlyList<BackupMergeGroup> MergeGroups => [new(Name, BackupMergeGroupKind.Settings)];

    // No raw shape or typed check existed: a malformed value is the unreadable-file refusal of the binding.
    public string? Validate(JsonElement value, BackupValidationPhase phase) => null;

    public void Bind(JsonElement value, JsonSerializerOptions json) => Read(value, json);

    public async Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken)
    {
        // Absent while the default ranking is in use.
        var preference = await models.GetInstanceById<PriceSourcePreference>(PriceSourcePreferenceId.For(context.Workspace).Value).WaitAsync(cancellationToken);
        return preference is { Sources.Length: > 0 }
            ? JsonSerializer.SerializeToElement(new PriceSourcePreferenceBackup([.. preference.Sources]), context.Json)
            : null;
    }

    public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side) =>
        Read(value, side.Json) is { } preference ? [new(null, string.Empty, JsonSerializer.Serialize(preference, side.Json), value)] : [];

    public JsonElement Merge(IEnumerable<BackupEntry> selected) => selected.First().Value;

    public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context)
    {
        if (Read(value, context.Json) is not { Sources: { Length: > 0 and <= WorkspaceImportLimits.MaxPriceSources } sources } || context.Providers is null)
            return Refused($"The price source preferences section {Invalid}");
        // The command's own check: distinct sources this installation can rank, each with a maximum age.
        var set = new SetPriceSourcePreference(context.Workspace, false, sources);
        if (!set.Provide(new WorkspaceContents(context.Workspace, false, [], []), context.Providers).TryGetResult(out var id))
            return Refused($"The price source preferences section {Invalid}");
        return new([set.Handle(id)], 0, string.Empty) { Summaries = [new(Name, sources.Length, 0)] };
    }

    public Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
        JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken) => Task.FromResult<ValidationResult?>(null);

    static BackupSectionPlan Refused(string text) => new([], 0, string.Empty) { Refusal = text };

    // The file's reader binds names without regard to case.
    static PriceSourcePreferenceBackup? Read(JsonElement value, JsonSerializerOptions json) =>
        value.Deserialize<PriceSourcePreferenceBackup>(new JsonSerializerOptions(json) { PropertyNameCaseInsensitive = true });
}
