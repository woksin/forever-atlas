using System.Text.Json;
using System.Text.Json.Serialization;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.ReadModels;
using Cratis.DependencyInjection;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Talents.Plans;
using ForeverAtlas.Characters.Talents.SavingBuild;
using ForeverAtlas.Characters.Talents.SettingTarget;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Characters.Talents.Backup;

/// <summary>The authored allocations and the one target of a character, by the original workspace's character identity. A copy of the central export row.</summary>
internal sealed record TalentPlanBackup(Guid CharacterId, TalentBuild[] Builds, TalentBuildId? TargetBuildId)
{
    internal static bool Valid(TalentPlanBackup[] entries) => entries.Length <= WorkspaceImportLimits.MaxCharacters &&
        entries.All(entry => entry is not null && entry.IsValid()) && entries.DistinctBy(entry => entry.CharacterId).Count() == entries.Length;

    bool IsValid() => CharacterId != Guid.Empty && Builds is { Length: > 0 and <= CharacterTalentPlans.MaximumBuilds } &&
        Builds.All(build => build is { Id.Value: var id } && id != Guid.Empty && TalentBuildName.IsValid(build.Name) &&
            PlannedTalent.ValidAllocation(build.Talents)) && Builds.DistinctBy(build => build.Id).Count() == Builds.Length &&
        (TargetBuildId is null || Builds.Any(build => build.Id == TargetBuildId));

    internal TalentBuild[] CanonicalBuilds() => [.. Builds.OrderBy(build => build.Id.Value).Select(build => build with
    {
        Name = new(build.Name.Value.Trim()),
        Talents = [.. build.Talents.OrderBy(talent => talent.TreeIndex).ThenBy(talent => talent.Index)]
    })];
}

/// <summary>
/// The talent builds and target of each character. Shadowed until the central step is released (legacy
/// <c>WorkspaceImportTalentPlans.AddTalentPlans</c>, the <c>Placed</c> compare in <c>WorkspaceMerge</c> and the admission check of <c>Merging</c>).
/// </summary>
[Scoped]
public sealed class TalentPlansSection(IReadModels models) : IWorkspaceBackupSection
{
    const string Invalid = "is not something Forever Atlas would have exported, so nothing was imported.";
    const string InvalidFile = "The file contains invalid or duplicate talent plans.";

    // Lenient on enum spelling: the application's own options already vetted the file in Bind.
    static readonly JsonSerializerOptions Lenient = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    public string Name => WorkspaceImportSections.TalentPlans;

    public int MaximumEntries => WorkspaceImportLimits.MaxCharacters;

    public IReadOnlyList<string> DependsOn => ["accountExports", "characterIdentities", "characterIdentityDecisions"];

    // Restore 150, compare 190, admission 10 (first), typed validity 30.
    public WorkspaceBackupPosition Position => WorkspaceBackupLegacy.Of(Name);

    // The legacy caps, repeated exactly.
    public IReadOnlyList<BackupCapRule> CapRules =>
    [
        Cap(WorkspaceImportLimits.MaxCharacters, "talentPlans"),
        Cap(CharacterTalentPlans.MaximumBuilds, "talentPlans", "*", "builds"),
        Cap(PlannedTalent.MaximumEntries, "talentPlans", "*", "builds", "*", "talents")
    ];

    // Legacy: one set per character, compared where the character lands; routed rows are kept.
    public IReadOnlyList<BackupMergeGroup> MergeGroups =>
        [new(Name, BackupMergeGroupKind.Entries, WorkspaceImportLimits.MaxCharacters) { Placement = BackupRowPlacement.LandedKeepRouted }];

    public async Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken)
    {
        var workspace = context.Workspace;
        var rows = (await models.Current<CharacterTalentPlans>(row => row.WorkspaceId == workspace).WaitAsync(cancellationToken))
            .Where(row => row.Builds.Length > 0 && context.SelectedCharacterIds.Contains(row.Id.Value))
            .Select(row => new TalentPlanBackup(row.Id.Value, row.Builds, row.TargetBuildId)).OrderBy(row => row.CharacterId).ToArray();
        return rows.Length == 0 ? null : JsonSerializer.SerializeToElement(rows, context.Json);
    }

    // Binds as the legacy deserialization did; a failure refuses the file as unreadable.
    public void Bind(JsonElement value, JsonSerializerOptions json) => value.Deserialize<TalentPlanBackup[]>(json);

    public string? Validate(JsonElement value, BackupValidationPhase phase)
    {
        if (phase != BackupValidationPhase.Typed) return null;
        try
        {
            return value.Deserialize<TalentPlanBackup[]>(Lenient) is { } plans && !TalentPlanBackup.Valid(plans) ? InvalidFile : null;
        }
        catch (JsonException)
        {
            return InvalidFile;
        }
    }

    public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side) =>
        [.. (value.Deserialize<TalentPlanBackup[]>(Reading(side.Json)) ?? []).Select(row => new BackupEntry(
            row.CharacterId, string.Empty, JsonSerializer.Serialize(new object?[] { row.CanonicalBuilds(), row.TargetBuildId }),
            JsonSerializer.SerializeToElement(row, side.Json)))];

    public JsonElement Merge(IEnumerable<BackupEntry> selected) => JsonSerializer.SerializeToElement(selected.Select(row => row.Value));

    // A character's plan set merges as a unit, only into an empty destination, guarded against edits since the preview.
    public async Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
        JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken)
    {
        foreach (var source in events.Where(entry => entry.Event is TalentBuildSaved).Select(entry => entry.EventSourceId.Value).Distinct())
        {
            if (!await WorkspaceMergeChecks.Execute<bool>(pipeline, new CheckTalentPlanMergeEligibility(new(Guid.Parse(source))), cancellationToken))
                return ValidationResult.Error("Talent plans changed in the destination. Preview the merge again.");
        }

        return null;
    }

    public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context)
    {
        const string code = WorkspaceImportWarnings.TalentPlansCharacterUnavailable;
        if (value.Deserialize<TalentPlanBackup[]>(context.Json) is not { Length: > 0 } entries) return new([], 0, code) { Summaries = [] };
        if (!TalentPlanBackup.Valid(entries)) return new([], 0, code) { Refusal = $"The talent plans section {Invalid}" };

        var owners = new HashSet<CharacterId>();
        var events = new List<EventForEventSourceId>();
        var restored = 0;
        foreach (var entry in entries)
        {
            var character = context.Entered(entry.CharacterId);
            if (character is null || context.IsRetiredHere(character) || context.IsLinkedAway(entry.CharacterId)) continue;
            if (!owners.Add(character)) return new([], 0, code) { Refusal = $"The talent plans section {Invalid}" };

            foreach (var build in entry.CanonicalBuilds()) events.Add(new(character, new TalentBuildSaved(context.Workspace, build)));
            if (entry.TargetBuildId is { } target) events.Add(new(character, new TalentBuildTargetSet(context.Workspace, target)));
            restored++;
        }

        // Several events per character, so the row counts the characters restored and left out, as the legacy row did; each one left out warns once.
        var skipped = entries.Length - restored;
        return new(events, 0, code)
        {
            Summaries = [new(Name, restored, skipped)],
            Warnings = skipped > 0 ? new Dictionary<string, int> { [code] = skipped } : new Dictionary<string, int>()
        };
    }

    static BackupCapRule Cap(int limit, params string[] path) => new(path, limit, WorkspaceBackupLegacy.CapOrder(path));

    static JsonSerializerOptions Reading(JsonSerializerOptions json) => new(json) { PropertyNameCaseInsensitive = true };
}
