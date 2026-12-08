using System.Text.Json;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.ReadModels;
using Cratis.DependencyInjection;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Leveling.Preferences;
using ForeverAtlas.Progression.Leveling.Route;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Exporting;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Progression.Leveling.Backup;

/// <summary>
/// The leveling preferences each character chose. Shadowed until the central step is released (legacy
/// <c>WorkspaceImportPlan.AddLevelingPreferences</c>, <c>WorkspaceMerge</c> leveling preference rows and <c>LevelingPreferencesExport</c>).
/// </summary>
[Scoped]
public sealed class LevelingPreferencesSection(IReadModels models) : IWorkspaceBackupSection
{
    const string Invalid = "is not something Forever Atlas would have exported, so nothing was imported.";

    public string Name => "levelingPreferences";

    // Legacy WorkspaceImportLimits.MaxCharacters.
    public int MaximumEntries => WorkspaceImportLimits.MaxCharacters;

    // The legacy step resolved characters through the identity rows alone.
    public IReadOnlyList<string> DependsOn => ["accountExports", "characterIdentities", "characterIdentityDecisions"];

    // Restore 250, compare 300; no admission, shape or typed check.
    public WorkspaceBackupPosition Position => WorkspaceBackupLegacy.Of(Name);

    // The legacy cap on the section's own array keeps its place in the cap order.
    public IReadOnlyList<BackupCapRule> CapRules =>
        [new([Name], MaximumEntries, WorkspaceBackupLegacy.CapOrder(Name))];

    // One choice for the whole section, matched by the character's name, never capped (legacy Rows without a cap).
    public IReadOnlyList<BackupMergeGroup> MergeGroups =>
        [new(Name, BackupMergeGroupKind.Settings)];

    // The legacy export never reported this section as over a limit.
    public IEnumerable<ExportOverLimit> OverLimits(JsonElement captured) => [];

    public async Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken)
    {
        var rows = new List<LevelingPreferencesExport>();
        foreach (var character in context.SelectedCharacterIds.OrderBy(id => id))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (LevelingPreferencesExport.From(character, await models.GetInstanceById<LevelingState>(character).WaitAsync(cancellationToken)) is { } row)
                rows.Add(row);
        }

        return rows.Count == 0 ? null : JsonSerializer.SerializeToElement(rows.ToArray(), context.Json);
    }

    // Binds as the legacy deserialization did; a failure refuses the file as unreadable.
    public void Bind(JsonElement value, JsonSerializerOptions json) => value.Deserialize<LevelingPreferencesExport[]>(Reading(json));

    public string? Validate(JsonElement value, BackupValidationPhase phase) => null;

    public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side) =>
        [.. (value.Deserialize<LevelingPreferencesExport[]>(Reading(side.Json)) ?? []).Where(row => row is not null).Select(row => new BackupEntry(
            null, side.Who(row.CharacterId)!, JsonSerializer.Serialize(new object?[] { row.Style, row.AvoidPvp, row.Solo, row.Horizon }),
            JsonSerializer.SerializeToElement(row, side.Json)))];

    public JsonElement Merge(IEnumerable<BackupEntry> selected) => JsonSerializer.SerializeToElement(selected.Select(row => row.Value));

    public Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
        JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken) => Task.FromResult<ValidationResult?>(null);

    public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context)
    {
        var code = WorkspaceImportWarnings.LevelingCharacterNotFound;
        BackupSectionPlan Refused(string text) => new([], 0, code) { Refusal = text };

        if (value.Deserialize<LevelingPreferencesExport[]>(Reading(context.Json)) is not { } preferences) return new([], 0, code) { Summaries = [] };
        var validator = new SetLevelingPreferencesValidator();
        var seen = new HashSet<Guid>();
        var events = new List<EventForEventSourceId>();
        var skipped = 0;
        foreach (var preference in preferences)
        {
            if (preference is null || preference.CharacterId == Guid.Empty || !seen.Add(preference.CharacterId))
                return Refused($"A leveling preference {Invalid}");
            // The legacy step used the identity the file names, whether or not the workspace has retired it.
            var owner = context.RawCharacter(preference.CharacterId);
            var set = new SetLevelingPreferences(owner ?? CharacterId.New(), preference.Style, preference.AvoidPvp, preference.Solo, new(preference.Horizon));
            if (!validator.Validate(set).IsValid) return Refused($"A leveling preference {Invalid}");
            if (owner is null)
            {
                skipped++;
                continue;
            }

            events.Add(new(owner, set.Handle()));
        }

        // The legacy step reported a row only when it restored or skipped something; the skipped ones are the single warning.
        return new(events, skipped, code) { Summaries = events.Count + skipped == 0 ? [] : null };
    }

    static JsonSerializerOptions Reading(JsonSerializerOptions json) => new(json) { PropertyNameCaseInsensitive = true };
}
