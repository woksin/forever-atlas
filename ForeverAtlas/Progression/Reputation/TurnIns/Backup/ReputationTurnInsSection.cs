using System.Text.Json;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.ReadModels;
using Cratis.DependencyInjection;
using ForeverAtlas.Progression.Reputation.TurnIns.Planning;
using ForeverAtlas.Progression.Reputation.TurnIns.Saving;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Exporting;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Progression.Reputation.TurnIns.Backup;

/// <summary>
/// The reputation turn-in recipes the player saved. Shadowed until the central step is released (legacy
/// <c>WorkspaceImportPlan.AddReputationTurnIns</c>, <c>WorkspaceMerge</c> turn-ins rows and <c>TurnInRecipeBackup</c>).
/// </summary>
[Scoped]
public sealed class ReputationTurnInsSection(IReadModels models) : IWorkspaceBackupSection
{
    const string Invalid = "is not something Forever Atlas would have exported, so nothing was imported.";

    // The legacy reader binds names without regard to case (WorkspaceImportFile phase 2).
    static readonly JsonSerializerOptions Reading = new(JsonSerializerDefaults.Web) { PropertyNameCaseInsensitive = true };

    public string Name => "reputationTurnIns";

    // Legacy TurnInRecipeBook.MaximumEntries.
    public int MaximumEntries => TurnInRecipeBook.MaximumEntries;

    public IReadOnlyList<string> DependsOn => [];

    // Restore 510, compare 510, raw array check (shape) 10, typed validity 80; no admission.
    public WorkspaceBackupPosition Position => WorkspaceBackupLegacy.Of(Name);

    // The legacy cap on the section's own array keeps its place in the cap order.
    public IReadOnlyList<BackupCapRule> CapRules =>
        [new([Name], MaximumEntries, WorkspaceBackupLegacy.CapOrder(Name))];

    // The merge compares entries and counts them against the legacy cap.
    public IReadOnlyList<BackupMergeGroup> MergeGroups => [new(Name, BackupMergeGroupKind.Entries, MaximumEntries)];

    // The legacy export reported no limit for this section.
    public IEnumerable<ExportOverLimit> OverLimits(JsonElement captured) => [];

    public async Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken)
    {
        var book = await models.GetInstanceById<TurnInRecipeBook>(context.Workspace.Value).WaitAsync(cancellationToken);
        return book?.Recipes is { Length: > 0 } recipes
            ? JsonSerializer.SerializeToElement(recipes.OrderBy(recipe => recipe.FactionId).ToArray(), context.Json)
            : null;
    }

    // Binds as the legacy deserialization did; a failure refuses the file as unreadable.
    public void Bind(JsonElement value, JsonSerializerOptions json) => value.Deserialize<TurnInRecipe[]>(Reading);

    public string? Validate(JsonElement value, BackupValidationPhase phase) => phase switch
    {
        BackupValidationPhase.Shape => value.ValueKind != JsonValueKind.Array ? "The reputation turn-ins section must be an array." : null,
        _ => Recipes(value) is { } recipes && !Valid(recipes) ? "The file contains invalid or duplicate reputation turn-in recipes." : null
    };

    public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side) =>
        [.. (Recipes(value) ?? []).Select(recipe => new BackupEntry(
            null, recipe.FactionId.ToString(System.Globalization.CultureInfo.InvariantCulture),
            JsonSerializer.Serialize(recipe.Trimmed(), side.Json), JsonSerializer.SerializeToElement(recipe, side.Json)))];

    public JsonElement Merge(IEnumerable<BackupEntry> selected) => JsonSerializer.SerializeToElement(selected.Select(row => row.Value));

    public Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
        JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken) => Task.FromResult<ValidationResult?>(null);

    public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context)
    {
        // The legacy step did nothing for an empty array: no events and no summary row.
        if (Recipes(value) is not { Length: > 0 } recipes) return new([], 0, Name) { Summaries = [] };
        if (!Valid(recipes)) return new([], 0, Name) { Refusal = $"The reputation turn-ins section {Invalid}" };

        var workspace = context.Workspace;
        EventForEventSourceId[] events =
            [.. recipes.Select(recipe => new EventForEventSourceId(workspace, new ReputationTurnInSaved(workspace, recipe.Trimmed())))];
        return new(events, 0, Name) { Summaries = [new(Name, recipes.Length, 0)] };
    }

    static TurnInRecipe[]? Recipes(JsonElement value) => value.Deserialize<TurnInRecipe[]>(Reading);

    // Legacy TurnInRecipeBackup.Valid.
    static bool Valid(TurnInRecipe[] recipes)
    {
        var seen = new HashSet<int>();
        return recipes.Length <= TurnInRecipeBook.MaximumEntries && recipes.All(recipe => recipe is not null &&
            recipe.IsValid() && seen.Add(recipe.FactionId));
    }
}
