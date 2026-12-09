using System.Text.Json;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.DependencyInjection;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Gear.Targets.Listing;
using ForeverAtlas.Progression.Gear.Targets.Setting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Progression.Gear.Targets.Backup;

/// <summary>One gear target of one character, as the backup file holds it. A copy of the central export row.</summary>
internal sealed record GearTargetBackup(Guid CharacterId, int Slot, int ItemId);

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
                    .Select(target => new GearTargetBackup(target.CharacterId.Value, target.Slot, target.ItemId)).ToArray(), context.Json)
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
        foreach (var entry in entries)
        {
            var character = context.Entered(entry.CharacterId);
            if (character is null || !context.IsActiveOwner(character))
            {
                unavailable++;
                continue;
            }

            events.Add(new(context.Workspace, new GearTargetSet(character, entry.Slot, entry.ItemId)));
        }

        // The row is the entries restored and the rest skipped; each skip carries the character-unavailable warning.
        var warnings = new Dictionary<string, int>();
        if (unavailable > 0) warnings[WorkspaceImportWarnings.GearTargetCharacterUnavailable] = unavailable;
        return new(events, 0, string.Empty) { Summaries = [new(Name, entries.Length - unavailable, unavailable)], Warnings = warnings };
    }

    public Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
        JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken) => Task.FromResult<ValidationResult?>(null);

    // The file's reader binds names without regard to case.
    static GearTargetBackup[]? Read(JsonElement value, JsonSerializerOptions json) =>
        value.Deserialize<GearTargetBackup[]>(new JsonSerializerOptions(json) { PropertyNameCaseInsensitive = true });

    static bool Valid(GearTargetBackup[] entries)
    {
        if (entries.Length > GearTargetList.MaximumTargets) return false;
        var seen = new HashSet<GearTargetBackup>();
        return entries.All(entry => entry is { ItemId: > 0 } && entry.CharacterId != Guid.Empty &&
            GearTarget.IsEquipmentSlot(entry.Slot) && seen.Add(entry));
    }
}
