using System.Text.Json;
using System.Text.Json.Serialization;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.ReadModels;
using Cratis.DependencyInjection;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Roles;
using ForeverAtlas.Characters.RosterPlan.Plans;
using ForeverAtlas.Characters.RosterPlan.Setting;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Exporting;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Characters.RosterPlan.Backup;

/// <summary>An authored plan keyed by its owner in the backup's character identity map. A copy of the central export row.</summary>
internal sealed record RosterPlanBackup(Guid CharacterId, RosterPlan Plan)
{
    internal static bool Valid(RosterPlanBackup[] entries) => entries.Length <= WorkspaceImportLimits.MaxCharacters &&
        entries.All(row => row is not null && row.CharacterId != Guid.Empty && RosterPlan.IsValid(row.Plan) && !row.Plan.IsEmpty) &&
        entries.DistinctBy(row => row.CharacterId).Count() == entries.Length;
}

/// <summary>
/// The roster plan the player authored for each alt. Shadowed until the central step is released (legacy
/// <c>WorkspaceImportPlan.AddRosterPlans</c>, <c>WorkspaceMerge.CompareEntries</c> and the admission check of <c>Merging</c>).
/// </summary>
[Scoped]
public sealed class RosterPlansSection(IReadModels models) : IWorkspaceBackupSection
{
    const string Invalid = "is not something Forever Atlas would have exported, so nothing was imported.";

    // Lenient on enum spelling: the application's own options already vetted the file in Bind.
    static readonly JsonSerializerOptions Lenient = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    public string Name => "rosterPlans";

    public int MaximumEntries => WorkspaceImportLimits.MaxCharacters;

    public IReadOnlyList<string> DependsOn => ["accountExports", "characterIdentities", "characterIdentityDecisions"];

    // Restore step 160, compare 200, admission 30 (after the talent plans), typed validity 50.
    public WorkspaceBackupPosition Position => WorkspaceBackupLegacy.Of(Name);

    // The legacy caps, repeated exactly.
    public IReadOnlyList<BackupCapRule> CapRules =>
    [
        Cap(WorkspaceImportLimits.MaxCharacters, "rosterPlans"),
        Cap(RosterPlan.MaximumSkillsPerGroup, "rosterPlans", "*", "plan", "professions"),
        Cap(RosterPlan.MaximumSkillsPerGroup, "rosterPlans", "*", "plan", "secondarySkills"),
        Cap(CharacterRolesSet.MaximumRoles, "rosterPlans", "*", "plan", "roles")
    ];

    // Legacy: one entry per character, compared where the character lands, never merged onto a linked-away character.
    public IReadOnlyList<BackupMergeGroup> MergeGroups =>
        [new(Name, BackupMergeGroupKind.Entries, WorkspaceImportLimits.MaxCharacters) { Placement = BackupRowPlacement.Landed }];

    // The legacy export reported no limit for this section.
    public IEnumerable<ExportOverLimit> OverLimits(JsonElement captured) => [];

    public async Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken)
    {
        var workspace = context.Workspace;
        var rows = (await models.Current<CharacterRosterPlan>(row => row.WorkspaceId == workspace).WaitAsync(cancellationToken))
            .Where(row => !row.Plan.IsEmpty && context.SelectedCharacterIds.Contains(row.Id.Value))
            .Select(row => new RosterPlanBackup(row.Id.Value, row.Plan)).OrderBy(row => row.CharacterId).ToArray();
        return rows.Length == 0 ? null : JsonSerializer.SerializeToElement(rows, context.Json);
    }

    // Binds as the legacy deserialization did; a failure refuses the file as unreadable.
    public void Bind(JsonElement value, JsonSerializerOptions json) => value.Deserialize<RosterPlanBackup[]>(json);

    public string? Validate(JsonElement value, BackupValidationPhase phase)
    {
        if (phase != BackupValidationPhase.Typed) return null;
        try
        {
            return value.Deserialize<RosterPlanBackup[]>(Lenient) is { } plans && !RosterPlanBackup.Valid(plans)
                ? "The file contains invalid or duplicate roster plans."
                : null;
        }
        catch (JsonException)
        {
            return "The file contains invalid or duplicate roster plans.";
        }
    }

    public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side) =>
        [.. (value.Deserialize<RosterPlanBackup[]>(Reading(side.Json)) ?? []).Select(row => new BackupEntry(
            row.CharacterId, string.Empty, JsonSerializer.Serialize(new object?[] { row.Plan.Canonical() }), JsonSerializer.SerializeToElement(row, side.Json)))];

    public JsonElement Merge(IEnumerable<BackupEntry> selected) => JsonSerializer.SerializeToElement(selected.Select(row => row.Value));

    // A character's plan merges only into a destination that holds none, guarded against a plan set since the preview.
    public async Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
        JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken)
    {
        foreach (var entry in events.Where(entry => entry.Event is RosterPlanSet))
        {
            if (!await WorkspaceMergeChecks.Execute<bool>(pipeline, new CheckRosterPlanMergeEligibility(new(Guid.Parse(entry.EventSourceId.Value))), cancellationToken))
                return ValidationResult.Error("Roster plans changed in the destination. Preview the merge again.");
        }

        return null;
    }

    public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context)
    {
        const string code = WorkspaceImportWarnings.RosterPlanCharacterUnavailable;
        if (value.Deserialize<RosterPlanBackup[]>(context.Json) is not { Length: > 0 } entries) return new([], 0, code) { Summaries = [] };
        if (!RosterPlanBackup.Valid(entries)) return new([], 0, code) { Refusal = $"The roster plans section {Invalid}" };

        var owners = new HashSet<CharacterId>();
        var events = new List<EventForEventSourceId>();
        var skipped = 0;
        foreach (var entry in entries)
        {
            var owner = context.Entered(entry.CharacterId);
            if (owner is null || context.IsRetiredHere(owner) || context.IsLinkedAway(entry.CharacterId))
            {
                skipped++;
                continue;
            }

            if (!owners.Add(owner)) return new([], 0, code) { Refusal = $"The roster plans section {Invalid}" };
            events.Add(new(owner, new RosterPlanSet(context.Workspace, entry.Plan.Canonical())));
        }

        // One event per restored plan, so the row counts the plans restored and the ones left out, as the legacy row did.
        return new(events, skipped, code);
    }

    static BackupCapRule Cap(int limit, params string[] path) => new(path, limit, WorkspaceBackupLegacy.CapOrder(path));

    static JsonSerializerOptions Reading(JsonSerializerOptions json) => new(json) { PropertyNameCaseInsensitive = true };
}
