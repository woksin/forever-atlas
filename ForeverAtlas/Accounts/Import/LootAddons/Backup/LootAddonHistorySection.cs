using System.Text.Json;
using System.Text.Json.Serialization;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.ReadModels;
using Cratis.DependencyInjection;
using ForeverAtlas.Accounts.Import.LootAddons.Reading;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Exporting;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Accounts.Import.LootAddons.Backup;

/// <summary>Own-character loot addon evidence: historical evidence of a full backup, never merged. Shadowed until the central step is released.</summary>
[Scoped]
public sealed class LootAddonHistorySection(IReadModels models) : IWorkspaceBackupSection
{
    const string Invalid = "is not something Forever Atlas would have exported, so nothing was imported.";

    static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };

    public string Name => "lootAddonHistory";

    // Legacy WorkspaceImportLimits.MaxLootAddonCharacters.
    public int MaximumEntries => WorkspaceImportLimits.MaxLootAddonCharacters;

    public IReadOnlyList<string> DependsOn => ["characterIdentities", "characterIdentityDecisions"];

    // Restore step 380, typed validity 110 and NotMerged slot 30: no compare, admission or raw-shape step.
    public WorkspaceBackupPosition Position => new(Restore: 380, Compare: -1, Typed: 110, NotMerged: 30);

    // Not merged: a merge only reports the section, so there is nothing for the player to choose.
    public IReadOnlyList<BackupMergeGroup> MergeGroups => [];

    // Legacy caps: the list, then each character's entries.
    public IReadOnlyList<BackupCapRule> CapRules =>
    [
        new(["lootAddonHistory"], MaximumEntries, WorkspaceBackupLegacy.CapOrder("lootAddonHistory")),
        new(["lootAddonHistory", "*", "entries"], CharacterLootAddonHistory.MaxEntries, WorkspaceBackupLegacy.CapOrder("lootAddonHistory", "*", "entries"))
    ];

    public async Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken)
    {
        var workspace = context.Workspace;
        var rows = (await models.Current<CharacterLootAddonHistory>(row => row.WorkspaceId == workspace).WaitAsync(cancellationToken))
            .OrderBy(row => row.Id.Value).Select(row => new LootAddonHistoryRow(row.Id.Value, row.Entries)).ToArray();
        return rows.Length == 0 ? null : JsonSerializer.SerializeToElement(rows, Json);
    }

    public string? Validate(JsonElement value, BackupValidationPhase phase) =>
        phase == BackupValidationPhase.Typed && value.Deserialize<LootAddonHistoryRow[]>(Json) is { } rows && !LootAddonHistoryRow.Valid(rows)
            ? "The file contains invalid or duplicate loot addon history."
            : null;

    public void Bind(JsonElement value, JsonSerializerOptions json) => value.Deserialize<LootAddonHistoryRow[]>(json);

    // Not a configurable section of the selective merge.
    public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side) => [];

    public JsonElement Merge(IEnumerable<BackupEntry> selected) => JsonSerializer.SerializeToElement(Array.Empty<LootAddonHistoryRow>(), Json);

    public Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
        JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken) => Task.FromResult<ValidationResult?>(null);

    public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context)
    {
        // A merge does not take it, and an absent or empty section reports no row.
        if (context.IsMerge) return None();
        if (value.ValueKind != JsonValueKind.Array) throw new JsonException();
        if (value.GetArrayLength() == 0) return None();
        var rows = value.Deserialize<LootAddonHistoryRow[]>(context.Json)!;
        if (!LootAddonHistoryRow.Valid(rows)) return Refused($"The loot addon history section {Invalid}");

        var owners = new HashSet<CharacterId>();
        var events = new List<EventForEventSourceId>();
        foreach (var row in rows)
        {
            if (context.Character(row.CharacterId) is not { } owner || !owners.Add(owner))
                return Refused($"A loot addon history character {Invalid}");

            events.Add(new(owner, new CharacterLootAddonEvidenceRecorded(context.Workspace, row.Entries)));
            if (context.CheckEventBudget(events.Count) is { } tooMany) return Refused(tooMany);
        }

        return new(events, 0, "lootAddonHistoryCharacterUnavailable") { Summaries = [new(Name, rows.Length, 0)] };
    }

    static BackupSectionPlan None() => new([], 0, "lootAddonHistoryCharacterUnavailable") { Summaries = [] };

    static BackupSectionPlan Refused(string refusal) => new([], 0, "lootAddonHistoryCharacterUnavailable") { Refusal = refusal, Summaries = [] };
}

/// <summary>Own-character evidence for a private backup; no source identifiers, names, links or raw text.</summary>
public sealed record LootAddonHistoryRow(Guid CharacterId, LootAddonEntry[] Entries)
{
    internal static bool Valid(LootAddonHistoryRow[] rows) => rows.All(row => row is { CharacterId: var id, Entries: { Length: > 0 } entries } &&
        id != Guid.Empty && entries.Length <= CharacterLootAddonHistory.MaxEntries && entries.All(entry => entry is not null && entry.IsValid()) &&
        entries.Count(entry => entry.IsSoftReserve) <= CharacterLootAddonHistory.MaxReserves &&
        entries.Count(entry => !entry.IsSoftReserve) <= CharacterLootAddonHistory.MaxAwards &&
        entries.DistinctBy(entry => entry.RecordId, StringComparer.OrdinalIgnoreCase).Count() == entries.Length) &&
        rows.DistinctBy(row => row.CharacterId).Count() == rows.Length;
}
