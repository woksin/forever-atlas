using System.Text.Json;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.ReadModels;
using Cratis.DependencyInjection;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Gear.Plan;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Exporting;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Progression.Gear.GoalSetting.Backup;

/// <summary>One character's open gear upgrade goal as the backup file holds it. A copy of the central export row.</summary>
internal sealed record GearUpgradeGoalBackup(Guid CharacterId, int Slot, int ItemId, string? PathKey, DateTimeOffset SetAt);

/// <summary>
/// The open gear upgrade goal of each character slot. Shadowed until the central step is released (legacy
/// <c>WorkspaceImportPlan.AddGearUpgradeGoals</c> and the <c>GearUpgradeGoals</c> rows of <c>WorkspaceMerge</c>).
/// </summary>
[Scoped]
public sealed class GearUpgradeGoalsSection(IReadModels models) : IWorkspaceBackupSection
{
    const string Invalid = "is not something Forever Atlas would have exported, so nothing was imported.";

    public string Name => WorkspaceImportSections.GearUpgradeGoals;

    public int MaximumEntries => WorkspaceImportLimits.MaxGearUpgradeGoals;

    public IReadOnlyList<string> DependsOn => ["accountExports", "characterIdentities", "characterIdentityDecisions"];

    // Restore 140, compare 170; no shape, typed or admission check existed.
    public WorkspaceBackupPosition Position => WorkspaceBackupLegacy.Of(Name);

    public IReadOnlyList<BackupCapRule> CapRules =>
        [new([Name], WorkspaceImportLimits.MaxGearUpgradeGoals, WorkspaceBackupLegacy.CapOrder("gearUpgradeGoals"))];

    // Legacy: keyed rows (character, slot) compared against the advisory snapshot, capped at the section limit.
    public IReadOnlyList<BackupMergeGroup> MergeGroups =>
        [new(Name, BackupMergeGroupKind.Entries, WorkspaceImportLimits.MaxGearUpgradeGoals) { Placement = BackupRowPlacement.Keyed }];

    // The legacy export reported no limit for this section.
    public IEnumerable<ExportOverLimit> OverLimits(JsonElement captured) => [];

    public async Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken)
    {
        var goals = new List<GearUpgradeGoalBackup>();
        foreach (var character in context.Characters.Where(character => context.SelectedCharacterIds.Contains(character.Id)).OrderBy(character => character.Id))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (await models.GetInstanceById<CharacterGearPlan>(character.Id).WaitAsync(cancellationToken) is { } plan)
                goals.AddRange(plan.Goals.Where(goal => goal.Open).OrderBy(goal => goal.Slot)
                    .Select(goal => new GearUpgradeGoalBackup(character.Id, goal.Slot, goal.Item.Value, goal.PathKey, goal.SetAt)));
        }

        return goals.Count == 0 ? null : JsonSerializer.SerializeToElement(goals.ToArray(), context.Json);
    }

    // No raw shape or typed check existed: a malformed value is the unreadable-file refusal of the binding.
    public string? Validate(JsonElement value, BackupValidationPhase phase) => null;

    public void Bind(JsonElement value, JsonSerializerOptions json) => Read(value, json);

    public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side) => [.. (Read(value, side.Json) ?? []).Select(goal => new BackupEntry(
        null, Text(side.Who(goal.CharacterId), goal.Slot), Text(goal.ItemId, goal.PathKey), JsonSerializer.SerializeToElement(goal, side.Json)))];

    public JsonElement Merge(IEnumerable<BackupEntry> selected) => JsonSerializer.SerializeToElement(selected.Select(row => row.Value));

    public Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
        JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken) => Task.FromResult<ValidationResult?>(null);

    public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context)
    {
        const string code = WorkspaceImportWarnings.GoalCharacterNotFound;
        var goals = Read(value, context.Json) ?? [];
        var events = new List<EventForEventSourceId>();
        int restored = 0, skipped = 0;
        var validator = new SetGearUpgradeGoalValidator();
        var seen = new HashSet<(Guid, int)>();
        foreach (var goal in goals)
        {
            // The character has one open goal per slot; two for one slot would leave whichever came last.
            if (goal is null || goal.CharacterId == Guid.Empty || !seen.Add((goal.CharacterId, goal.Slot)))
                return new([], 0, code) { Refusal = $"A gear upgrade goal {Invalid}" };
            var owner = context.RawCharacter(goal.CharacterId);
            var set = new SetGearUpgradeGoal(context.Workspace, owner ?? CharacterId.New(), new(goal.Slot), goal.ItemId, goal.PathKey);
            if (!validator.Validate(set).IsValid) return new([], 0, code) { Refusal = $"A gear upgrade goal {Invalid}" };
            if (owner is null)
            {
                skipped++;
                continue;
            }

            events.Add(new(owner, set.Event()) { Occurred = goal.SetAt });
            restored++;
        }

        // The legacy step added its row only when something was restored or skipped, and warned once per skipped goal.
        return new(events, 0, code)
        {
            Summaries = restored + skipped > 0 ? [new(Name, restored, skipped)] : [],
            Warnings = skipped > 0 ? new Dictionary<string, int> { [code] = skipped } : new Dictionary<string, int>()
        };
    }

    static string Text(params object?[] parts) => JsonSerializer.Serialize(parts);

    // The file's reader binds names without regard to case.
    static GearUpgradeGoalBackup[]? Read(JsonElement value, JsonSerializerOptions json) =>
        value.Deserialize<GearUpgradeGoalBackup[]>(new JsonSerializerOptions(json) { PropertyNameCaseInsensitive = true });
}
