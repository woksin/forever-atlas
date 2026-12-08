using System.Globalization;
using System.Text.Json;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.DependencyInjection;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Market.Watchlist.ListingWantedItems;
using ForeverAtlas.Market.Watchlist.SettingWantedItem;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Market.Watchlist.Backup;

/// <summary>One wanted item of one character, as the backup file holds it. A copy of the central export row.</summary>
internal sealed record WantedItemBackup(Guid OwnerId, int ItemId, long? TargetCopper, string? Note);

/// <summary>
/// The player-entered wanted items (ADR 0170). Legacy: capture <c>Exporting.WantedAsync</c>, restore <c>WorkspaceImportWantedItems.AddWantedItems</c>
/// (step 400), compare <c>WorkspaceMerge</c> (<c>Placed</c> by the owner, routed rows kept, guarded by the protected wanted list).
/// </summary>
[Scoped]
public sealed class WantedItemsSection(IReadModels models) : IWorkspaceBackupSection
{
    const string Invalid = "is not something Forever Atlas would have exported, so nothing was imported.";

    public string Name => WorkspaceImportSections.WantedItems;

    public int MaximumEntries => WantedList.MaximumItems;

    // Owners come from the identity rows and the catalog from the account exports, as the legacy step read them.
    public IReadOnlyList<string> DependsOn => ["accountExports", "characterIdentities", "characterIdentityDecisions"];

    // Restore 400, compare 440; no admission, raw shape or typed check existed.
    public WorkspaceBackupPosition Position => WorkspaceBackupLegacy.Of(Name);

    public IReadOnlyList<BackupCapRule> CapRules => [new([Name], WantedList.MaximumItems, WorkspaceBackupLegacy.CapOrder("wantedItems"))];

    // One guarded model of the workspace, so a differing entry can take the file's target and note.
    public IReadOnlyList<BackupMergeGroup> MergeGroups =>
        [new(Name, BackupMergeGroupKind.GuardedSettings, WantedList.MaximumItems) { Placement = BackupRowPlacement.LandedKeepRouted }];

    public async Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken)
    {
        var list = await models.GetInstanceById<WantedList>(context.Workspace.Value).WaitAsync(cancellationToken);
        return From(list) is { } entries ? JsonSerializer.SerializeToElement(entries, context.Json) : null;
    }

    public string? Validate(JsonElement value, BackupValidationPhase phase) => null;

    // The legacy deserialization of the file; a value that does not bind refuses the file as unreadable.
    public void Bind(JsonElement value, JsonSerializerOptions json) => Read(value, json);

    // The protected read stands in for the advisory snapshot; no wanted items is an absent value.
    public BackupGuarded? Guarded(BackupGuardedReads reads, JsonSerializerOptions json) =>
        new(From(reads.Get<WantedList>()) is { } entries ? JsonSerializer.SerializeToElement(entries, json) : null);

    public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side) =>
        [.. (Read(value, side.Json) ?? []).Where(entry => entry is not null).Select(entry => new BackupEntry(
            entry.OwnerId, entry.ItemId.ToString(CultureInfo.InvariantCulture),
            JsonSerializer.Serialize(new object?[] { entry.TargetCopper, Clean(entry.Note) }),
            JsonSerializer.SerializeToElement(entry, side.Json)))];

    public JsonElement Merge(IEnumerable<BackupEntry> selected) => JsonSerializer.SerializeToElement(selected.Select(row => row.Value));

    public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context)
    {
        if (Read(value, context.Json) is not { Length: > 0 } entries) return new([], 0, string.Empty) { Summaries = [] };
        if (!ValidIdentities(entries)) return Refused($"The wanted items section {Invalid}");

        var validator = new SetWantedItemValidator();
        var events = new List<EventForEventSourceId>();
        var warnings = new Dictionary<string, int>();
        var restored = 0;
        foreach (var entry in entries)
        {
            var owner = context.Entered(entry.OwnerId);
            var set = new SetWantedItem(context.Workspace, owner ?? new CharacterId(entry.OwnerId), entry.ItemId, entry.TargetCopper, entry.Note);
            var observed = context.ItemInfo(entry.ItemId);
            // A file always holds the catalog entry of an item it wants. A merge may leave the catalog out, and
            // then the entry is left out too: nothing is wanted that the workspace has not observed (ADR 0191).
            if (!validator.Validate(set).IsValid || (!observed && !context.IsMerge)) return Refused($"A wanted item {Invalid}");
            if (!observed)
            {
                Warn(WorkspaceImportWarnings.WantedItemNotInCatalog);
                continue;
            }

            if (owner is null || !context.IsActiveOwner(owner))
            {
                Warn(WorkspaceImportWarnings.WantedItemOwnerUnavailable);
                continue;
            }

            events.Add(new(context.Workspace, set.ToEvent()));
            restored++;
        }

        // The row is the entries restored and the rest skipped; each skip carries its own warning code.
        return new(events, 0, string.Empty) { Summaries = [new(Name, restored, entries.Length - restored)], Warnings = warnings };

        void Warn(string code) => warnings[code] = warnings.GetValueOrDefault(code) + 1;
    }

    public Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
        JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken) => Task.FromResult<ValidationResult?>(null);

    static BackupSectionPlan Refused(string text) => new([], 0, string.Empty) { Refusal = text, Summaries = [] };

    static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    static WantedItemBackup[]? From(WantedList? list) => list?.Items is { Length: > 0 } items
        ? [.. items.OrderBy(item => item.OwnerId.Value).ThenBy(item => item.ItemId)
            .Select(item => new WantedItemBackup(item.OwnerId.Value, item.ItemId, item.TargetCopper, item.Note))]
        : null;

    // The file's reader binds names without regard to case.
    static WantedItemBackup[]? Read(JsonElement value, JsonSerializerOptions json) =>
        value.Deserialize<WantedItemBackup[]>(new JsonSerializerOptions(json) { PropertyNameCaseInsensitive = true });

    static bool ValidIdentities(WantedItemBackup[] entries)
    {
        if (entries.Length > WantedList.MaximumItems) return false;
        var seen = new HashSet<(Guid Owner, int Item)>();
        return entries.All(entry => entry is not null && seen.Add((entry.OwnerId, entry.ItemId)));
    }
}
