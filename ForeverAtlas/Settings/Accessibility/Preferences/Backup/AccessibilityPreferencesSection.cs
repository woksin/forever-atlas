using System.Text.Json;
using System.Text.Json.Serialization;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.DependencyInjection;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Settings.Accessibility.Preferences.Backup;

/// <summary>
/// The accessibility display preferences of the workspace: one value, taken or kept as a whole. Its destination is the protected read of the
/// merge command. Legacy: capture Exporting.cs (accessibilityPreferences), restore WorkspaceImportPlan.AddAccessibilityPreferences,
/// compare WorkspaceMerge.CompareSettings (guarded setting), overlay WorkspaceMergeGuards.Over.
/// </summary>
[Scoped]
public sealed class AccessibilityPreferencesSection(IReadModels models) : IWorkspaceBackupSection
{
    const string Invalid = "is not something Forever Atlas would have exported, so nothing was imported.";

    public string Name => "accessibilityPreferences";

    // A singleton: the legacy list of caps has no row for it.
    public int MaximumEntries => 1;

    public IReadOnlyList<string> DependsOn => [];

    // Restore step 270, compare step 310, no admission, no shape or typed check (legacy table).
    public WorkspaceBackupPosition Position => WorkspaceBackupLegacy.Of(Name);

    public IReadOnlyList<BackupCapRule> CapRules => [];

    public IReadOnlyList<BackupMergeGroup> MergeGroups => [new(Name, BackupMergeGroupKind.GuardedSettings)];

    public async Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken)
    {
        var preferences = await models.GetInstanceById<AccessibilityPreferences>(context.Workspace.Value).WaitAsync(cancellationToken);
        return preferences is null ? null : JsonSerializer.SerializeToElement(Row.From(preferences), context.Json);
    }

    public string? Validate(JsonElement value, BackupValidationPhase phase) => null;

    // The legacy deserialization of the file; a value that does not bind refuses the file as unreadable.
    public void Bind(JsonElement value, JsonSerializerOptions json) => value.Deserialize<Row>(json);

    // The protected read stands in for the advisory snapshot; no read removes it.
    public BackupGuarded? Guarded(BackupGuardedReads reads, JsonSerializerOptions json) =>
        new(reads.Get<AccessibilityPreferences>() is { } preferences ? JsonSerializer.SerializeToElement(Row.From(preferences), json) : null);

    public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side) =>
        [new(null, string.Empty, JsonSerializer.Serialize(value.Deserialize<Row>(side.Json)!, side.Json), value)];

    public JsonElement Merge(IEnumerable<BackupEntry> selected) => selected.First().Value;

    public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context)
    {
        var accessibility = value.Deserialize<Row>(context.Json)!;
        var set = new SetAccessibilityPreferences(context.Workspace, accessibility.ReducedMotion, accessibility.Contrast, accessibility.TextScalePercent,
            accessibility.TimeFormat, RowDensity: accessibility.RowDensity, ChipIcons: accessibility.ChipIcons);
        if (!new SetAccessibilityPreferencesValidator().Validate(set).IsValid)
            return new([], 0, string.Empty) { Refusal = $"The accessibility preferences section {Invalid}" };

        return new([new(context.Workspace, set.Handle())], 0, string.Empty);
    }

    public Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
        JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken) => Task.FromResult<ValidationResult?>(null);

    /// <summary>The file's shape of the value; a slice-local copy of the central export row.</summary>
    internal sealed record Row(ReducedMotion ReducedMotion, ContrastLevel Contrast, int TextScalePercent, TimeFormat TimeFormat,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] RowDensity? RowDensity = null,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] bool? ChipIcons = null)
    {
        internal static Row From(AccessibilityPreferences preferences) =>
            new(preferences.ReducedMotion, preferences.Contrast, preferences.TextScalePercent, preferences.TimeFormat,
                RowDensity: preferences.RowDensity, ChipIcons: preferences.ChipIcons);
    }
}
