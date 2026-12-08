using System.Text.Json;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.DependencyInjection;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Today.Planning;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Today.Preferences.Setting.Backup;

/// <summary>
/// The planning preferences of the workspace: one value, taken or kept as a whole. Its destination is the protected read of the merge
/// command. Legacy: capture Exporting.cs (planningPreferences), restore WorkspaceImportPreferences.AddPlanningPreferences,
/// compare WorkspaceMerge.CompareSettings (guarded setting, SetAt left out of the comparison), overlay WorkspaceMergeGuards.Over.
/// </summary>
[Scoped]
public sealed class PlanningPreferencesSection(IReadModels models) : IWorkspaceBackupSection
{
    const string Invalid = "is not something Forever Atlas would have exported, so nothing was imported.";

    public string Name => "planningPreferences";

    // A singleton: the section has no array cap of its own (the kind lists are capped as nested caps below).
    public int MaximumEntries => 1;

    public IReadOnlyList<string> DependsOn => [];

    // Restore step 240, compare step 290, no admission, no shape or typed check (legacy table).
    public WorkspaceBackupPosition Position => WorkspaceBackupLegacy.Of(Name);

    // The legacy rows of WorkspaceImportLimits._caps for the two kind lists, at their legacy order.
    public IReadOnlyList<BackupCapRule> CapRules =>
    [
        new(["planningPreferences", "avoidedKinds"], ActivityKinds.All.Length, WorkspaceBackupLegacy.CapOrder("planningPreferences", "avoidedKinds")),
        new(["planningPreferences", "preferredKinds"], ActivityKinds.All.Length, WorkspaceBackupLegacy.CapOrder("planningPreferences", "preferredKinds"))
    ];

    public IReadOnlyList<BackupMergeGroup> MergeGroups => [new(Name, BackupMergeGroupKind.GuardedSettings)];

    public async Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken)
    {
        var preferences = await models.GetInstanceById<PlanningPreferences>(context.Workspace.Value).WaitAsync(cancellationToken);
        return Row.From(preferences) is { } row ? JsonSerializer.SerializeToElement(row, context.Json) : null;
    }

    public string? Validate(JsonElement value, BackupValidationPhase phase) => null;

    // The legacy deserialization of the file; a value that does not bind refuses the file as unreadable.
    public void Bind(JsonElement value, JsonSerializerOptions json) => value.Deserialize<Row>(json);

    // The protected read stands in for the advisory snapshot; a read that was never set removes it, as the export does.
    public BackupGuarded? Guarded(BackupGuardedReads reads, JsonSerializerOptions json) =>
        new(Row.From(reads.Get<PlanningPreferences>()) is { } row ? JsonSerializer.SerializeToElement(row, json) : null);

    public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side) =>
        [new(null, string.Empty, JsonSerializer.Serialize(value.Deserialize<Row>(side.Json)! with { SetAt = default }, side.Json), value)];

    public JsonElement Merge(IEnumerable<BackupEntry> selected) => selected.First().Value;

    public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context)
    {
        var planning = value.Deserialize<Row>(context.Json)!;
        var refusal = new BackupSectionPlan([], 0, string.Empty) { Refusal = $"The planning preferences section {Invalid}" };
        // The command keeps the first of a repeated kind, and the screen cannot put one kind in both lists (avoid and prefer).
        if (planning is not { Objective: not null, AvoidedKinds: not null, PreferredKinds: not null } || planning.SetAt == default ||
            planning.AvoidedKinds.Any(kind => kind is null) || planning.PreferredKinds.Any(kind => kind is null) ||
            planning.AvoidedKinds.Distinct().Count() != planning.AvoidedKinds.Length ||
            planning.PreferredKinds.Distinct().Count() != planning.PreferredKinds.Length ||
            planning.AvoidedKinds.Intersect(planning.PreferredKinds).Any())
            return refusal;
        var set = new SetPlanningPreferences(context.Workspace, new(planning.Objective), planning.AvailableMinutes, planning.ReserveCopper, planning.MaxRisk,
            planning.AvoidedKinds.Select(kind => new PlanningActivityKind(kind)), planning.PreferredKinds.Select(kind => new PlanningActivityKind(kind)),
            planning.GoldWeight, planning.ProgressWeight, planning.RiskWeight, planning.PreferenceWeight, planning.DemoteContentAffected);
        if (!new SetPlanningPreferencesValidator().Validate(set).IsValid) return refusal;

        // Entered text keeps the time it was entered, as the read models show it.
        return new([new(context.Workspace, set.Handle()) { Occurred = planning.SetAt }], 0, string.Empty);
    }

    public Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
        JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken) => Task.FromResult<ValidationResult?>(null);

    /// <summary>The file's shape of the value; a slice-local copy of the central export row.</summary>
    internal sealed record Row(
        string Objective, int AvailableMinutes, long ReserveCopper, double MaxRisk, string[] AvoidedKinds, string[] PreferredKinds,
        double GoldWeight, double ProgressWeight, double RiskWeight, double PreferenceWeight, bool DemoteContentAffected, DateTimeOffset SetAt)
    {
        internal static Row? From(PlanningPreferences? preferences) => preferences is not { SetAt: { } setAt } ? null : new(
            preferences.Objective, preferences.AvailableMinutes, preferences.ReserveCopper?.Value ?? 0, preferences.MaxRisk, [.. preferences.AvoidedKinds],
            [.. preferences.PreferredKinds], preferences.GoldWeight, preferences.ProgressWeight, preferences.RiskWeight, preferences.PreferenceWeight,
            preferences.DemoteContentAffected, setAt);
    }
}
