using System.Text.Json;
using System.Text.Json.Serialization;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.DependencyInjection;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Gear.Targets.Horizon;
using ForeverAtlas.Progression.Gear.Targets.Listing;
using ForeverAtlas.Progression.Gear.Targets.Ranking;
using ForeverAtlas.Progression.Gear.Targets.Setting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Progression.Gear.Targets.Backup;

/// <summary>One gear target of one character, as the backup file holds it. A copy of the central export row.</summary>
internal sealed record GearTargetBackup(Guid CharacterId, int Slot, int ItemId,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] int? Rank = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] GearTargetHorizon? Horizon = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? SourceNote = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? GuideLink = null);

/// <summary>
/// The player-entered gear targets (ADR 0221). Legacy: capture <c>Exporting.GearTargetsAsync</c>, restore
/// <c>WorkspaceImportGearTargets.AddGearTargets</c> (step 410), compare <c>WorkspaceMerge</c> (<c>Placed</c> by the character, routed rows kept).
/// </summary>
[Scoped]
public sealed class GearTargetsSection(IReadModels models) : IWorkspaceBackupSection
{
    const string Invalid = "is not something Forever Atlas would have exported, so nothing was imported.";

    public string Name => WorkspaceImportSections.GearTargets;

    public int MaximumEntries => GearTargetList.MaximumTargets;

    // Owners come from the identity rows, as the legacy step read them.
    public IReadOnlyList<string> DependsOn => ["characterIdentities", "characterIdentityDecisions"];

    // Restore 410, compare 450; no admission and no raw shape or typed check existed.
    public WorkspaceBackupPosition Position => WorkspaceBackupLegacy.Of(Name);

    public IReadOnlyList<BackupCapRule> CapRules => [new([Name], GearTargetList.MaximumTargets, WorkspaceBackupLegacy.CapOrder("gearTargets"))];

    // One entry per character and slot item; skipping or adding new, with routed rows kept (legacy Placed without skipRouted).
    public IReadOnlyList<BackupMergeGroup> MergeGroups =>
        [new(Name, BackupMergeGroupKind.Entries, GearTargetList.MaximumTargets) { Placement = BackupRowPlacement.LandedKeepRouted }];

    public async Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken)
    {
        var list = await models.GetInstanceById<GearTargetList>(context.Workspace.Value).WaitAsync(cancellationToken);
        return list?.Targets is { Length: > 0 } targets
            ? JsonSerializer.SerializeToElement(
                targets.OrderBy(target => target.CharacterId.Value).ThenBy(target => target.Slot).ThenBy(target => target.ItemId)
                    .Select(target => new GearTargetBackup(target.CharacterId.Value, target.Slot, target.ItemId,
                        target.Rank, target.Horizon, target.SourceNote?.Value, target.GuideLink?.Value)).ToArray(), context.Json)
            : null;
    }

    public string? Validate(JsonElement value, BackupValidationPhase phase) => null;

    // The legacy deserialization of the file; a value that does not bind refuses the file as unreadable.
    public void Bind(JsonElement value, JsonSerializerOptions json) => Read(value, json);

    public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side) =>
        [.. (Read(value, side.Json) ?? []).Where(entry => entry is not null).Select(entry => new BackupEntry(
            entry.CharacterId, JsonSerializer.Serialize(new object?[] { entry.Slot, entry.ItemId }), string.Empty,
            JsonSerializer.SerializeToElement(entry, side.Json)))];

    public JsonElement Merge(IEnumerable<BackupEntry> selected) => JsonSerializer.SerializeToElement(selected.Select(row => row.Value));

    public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context)
    {
        if (Read(value, context.Json) is not { Length: > 0 } entries) return new([], 0, string.Empty) { Summaries = [] };
        if (!Valid(entries)) return new([], 0, string.Empty) { Refusal = $"The gear targets section {Invalid}", Summaries = [] };

        var events = new List<EventForEventSourceId>();
        var unavailable = 0;
        // Replay positions in ascending order, regardless of the file's item order. A merge may select only some ranks.
        foreach (var entry in entries.OrderBy(entry => entry.Rank ?? int.MaxValue))
        {
            var character = context.Entered(entry.CharacterId);
            if (character is null || !context.IsActiveOwner(character))
            {
                unavailable++;
                continue;
            }

            events.AddRange(RestoreTarget(entry, context.Workspace, character));
        }

        return SummarizeRestore(events, entries.Length, unavailable);
    }

    BackupSectionPlan SummarizeRestore(List<EventForEventSourceId> events, int entries, int unavailable)
    {
        // Count restored targets, not their events; each skip carries the character-unavailable warning.
        var warnings = new Dictionary<string, int>();
        if (unavailable > 0) warnings[WorkspaceImportWarnings.GearTargetCharacterUnavailable] = unavailable;
        return new(events, 0, string.Empty) { Summaries = [new(Name, entries - unavailable, unavailable)], Warnings = warnings };
    }

    static IEnumerable<EventForEventSourceId> RestoreTarget(GearTargetBackup entry, WorkspaceId workspace, CharacterId character)
    {
        yield return new(workspace, new GearTargetSet(character, entry.Slot, entry.ItemId));
        if (entry.Rank is { } rank) yield return new(workspace, new GearTargetRanked(character, entry.Slot, entry.ItemId, rank));
        if (entry.Horizon is { } horizon) yield return new(workspace, new GearTargetHorizonSet(character, entry.Slot, entry.ItemId, horizon));
        if (entry.SourceNote is not null || entry.GuideLink is not null)
            yield return new(workspace, new GearTargetSourceNoted(character, entry.Slot, entry.ItemId,
                entry.SourceNote is null ? null : new(entry.SourceNote), entry.GuideLink is null ? null : new(entry.GuideLink)));
    }

    public Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
        JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken) => Task.FromResult<ValidationResult?>(null);

    // The file's reader binds names without regard to case.
    static GearTargetBackup[]? Read(JsonElement value, JsonSerializerOptions json) =>
        value.Deserialize<GearTargetBackup[]>(new JsonSerializerOptions(json) { PropertyNameCaseInsensitive = true });

    static bool Valid(GearTargetBackup[] entries)
    {
        if (entries.Length > GearTargetList.MaximumTargets) return false;
        var seen = new HashSet<(Guid CharacterId, int Slot, int ItemId)>();
        return entries.All(entry => entry is { ItemId: > 0 } && entry.CharacterId != Guid.Empty &&
            GearTarget.IsEquipmentSlot(entry.Slot) && seen.Add((entry.CharacterId, entry.Slot, entry.ItemId)) && ValidDetails(entry));
    }

    static bool ValidDetails(GearTargetBackup entry) => entry.Rank is not (< 1 or > GearTargetList.MaximumTargets) &&
        (entry.Horizon is null || Enum.IsDefined(entry.Horizon.Value)) &&
        GearTargetSourceNote.IsValid(entry.SourceNote) && GearTargetGuideLink.IsValid(entry.GuideLink);
}
