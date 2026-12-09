using System.Text.Json;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.ReadModels;
using Cratis.DependencyInjection;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Reputation.GoalSetting;
using ForeverAtlas.Progression.Reputation.Progress;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Exporting;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Progression.Reputation.Backup;

/// <summary>One character's open reputation goal, as the backup file holds it. A copy of the central export row.</summary>
internal sealed record ReputationGoalBackup(Guid CharacterId, int Faction, ReputationStanding Target, DateTimeOffset SetAt);

/// <summary>
/// The open reputation goals per character. Shadowed until the central step is released (legacy
/// <c>WorkspaceImportPlan.AddReputationGoals</c> and the reputation rows of <c>WorkspaceMerge</c>).
/// </summary>
[Scoped]
public sealed class ReputationGoalsSection(IReadModels models) : IWorkspaceBackupSection
{
    const string Invalid = "is not something Forever Atlas would have exported, so nothing was imported.";

    public string Name => WorkspaceImportSections.ReputationGoals;

    public int MaximumEntries => WorkspaceImportLimits.MaxReputationGoals;

    public IReadOnlyList<string> DependsOn => ["accountExports", "characterIdentities", "characterIdentityDecisions"];

    // Restore step 130, compare 160.
    public WorkspaceBackupPosition Position => WorkspaceBackupLegacy.Of(Name);

    public IReadOnlyList<BackupCapRule> CapRules =>
        [new([Name], WorkspaceImportLimits.MaxReputationGoals, WorkspaceBackupLegacy.CapOrder("reputationGoals"))];

    // Legacy matched these rows by character name and faction, not by where the character lands.
    public IReadOnlyList<BackupMergeGroup> MergeGroups =>
        [new(Name, BackupMergeGroupKind.Entries, WorkspaceImportLimits.MaxReputationGoals) { Placement = BackupRowPlacement.Keyed }];

    // The legacy export reported no limit for this section.
    public IEnumerable<ExportOverLimit> OverLimits(JsonElement captured) => [];

    public async Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken)
    {
        var goals = new List<ReputationGoalBackup>();
        foreach (var character in context.Characters.Where(character => context.SelectedCharacterIds.Contains(character.Id)).OrderBy(character => character.Id))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (await models.GetInstanceById<ReputationState>(character.Id).WaitAsync(cancellationToken) is { } reputation)
                goals.AddRange(reputation.Goals.OrderBy(goal => goal.Faction.Value).Select(goal => new ReputationGoalBackup(character.Id, goal.Faction.Value, goal.Target, goal.SetAt)));
        }

        return goals.Count == 0 ? null : JsonSerializer.SerializeToElement(goals.ToArray(), context.Json);
    }

    // Binds as the legacy deserialization of the file did; a failure refuses the file as unreadable.
    public void Bind(JsonElement value, JsonSerializerOptions json) => Read(value, json);

    public string? Validate(JsonElement value, BackupValidationPhase phase) => null;

    public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side) => [.. (Read(value, side.Json) ?? []).Select(goal => new BackupEntry(null,
        Text(side.Who(goal.CharacterId), goal.Faction),
        Text(goal.Target),
        JsonSerializer.SerializeToElement(goal, side.Json)))];

    public JsonElement Merge(IEnumerable<BackupEntry> selected) => JsonSerializer.SerializeToElement(selected.Select(row => row.Value));

    public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context)
    {
        const string code = WorkspaceImportWarnings.GoalCharacterNotFound;
        var goals = Read(value, context.Json) ?? [];
        int restored = 0, skipped = 0;
        var validator = new SetReputationGoalValidator();
        var seen = new HashSet<(Guid, int)>();
        var events = new List<EventForEventSourceId>();
        foreach (var goal in goals)
        {
            if (goal is null || goal.CharacterId == Guid.Empty || !seen.Add((goal.CharacterId, goal.Faction))) return Refused($"A reputation goal {Invalid}");
            var owner = context.RawCharacter(goal.CharacterId);
            var set = new SetReputationGoal(context.Workspace, owner ?? CharacterId.New(), goal.Faction, goal.Target);
            if (!validator.Validate(set).IsValid) return Refused($"A reputation goal {Invalid}");
            if (owner is null)
            {
                skipped++;
                continue;
            }

            events.Add(new EventForEventSourceId(owner, set.Event()) { Occurred = goal.SetAt });
            restored++;
        }

        // The legacy row exists only when a goal was restored or left out; each left-out goal is one warning.
        return new(events, 0, code)
        {
            Summaries = restored + skipped > 0 ? [new(Name, restored, skipped)] : [],
            Warnings = skipped > 0 ? new Dictionary<string, int> { [code] = skipped } : new Dictionary<string, int>()
        };
    }

    public Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
        JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken) => Task.FromResult<ValidationResult?>(null);

    static BackupSectionPlan Refused(string text) => new([], 0, string.Empty) { Refusal = text };

    static string Text(params object?[] parts) => JsonSerializer.Serialize(parts);

    // The file's reader binds names without regard to case.
    static ReputationGoalBackup[]? Read(JsonElement value, JsonSerializerOptions json) =>
        value.Deserialize<ReputationGoalBackup[]>(new JsonSerializerOptions(json) { PropertyNameCaseInsensitive = true });
}
