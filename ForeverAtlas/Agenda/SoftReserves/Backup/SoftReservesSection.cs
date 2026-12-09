using System.Text.Json;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.DependencyInjection;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.SoftReserves.Listing;
using ForeverAtlas.Agenda.SoftReserves.Setting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Exporting;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Agenda.SoftReserves.Backup;

/// <summary>One soft-reserve memo as the backup file holds it. A copy of the central export row.</summary>
internal sealed record SoftReserveBackup(SoftReserveDetails Details, DateTimeOffset NotedAt);

/// <summary>
/// The player's own-character soft-reserve memos. Legacy: capture <c>SoftReserveExport.From</c>, typed validity (WorkspaceImportFile.cs:140),
/// restore <c>WorkspaceImportSoftReserves.AddSoftReserves</c>, compare <c>WorkspaceMerge</c> (placed by the landing character).
/// </summary>
[Scoped]
public sealed class SoftReservesSection(IReadModels models) : IWorkspaceBackupSection
{
    const string Invalid = "is not something Forever Atlas would have exported, so nothing was imported.";

    public string Name => WorkspaceImportSections.SoftReserves;

    public int MaximumEntries => SoftReserveBook.MaximumEntries;

    // The legacy step resolved characters through the identity rows alone.
    public IReadOnlyList<string> DependsOn => ["accountExports", "characterIdentities", "characterIdentityDecisions"];

    // Restore 520, compare 560, typed validity 100; no raw shape check and no admission.
    public WorkspaceBackupPosition Position => WorkspaceBackupLegacy.Of(Name);

    public IReadOnlyList<BackupCapRule> CapRules =>
        [new([Name], MaximumEntries, WorkspaceBackupLegacy.CapOrder(Name))];

    // The legacy export never reported this section over its limit.
    public IEnumerable<ExportOverLimit> OverLimits(JsonElement captured) => [];

    // Placed by the landing character; a routed row is left out, as the legacy placed comparison did.
    public IReadOnlyList<BackupMergeGroup> MergeGroups =>
        [new(Name, BackupMergeGroupKind.Entries, SoftReserveBook.MaximumEntries) { Placement = BackupRowPlacement.Landed }];

    public async Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken)
    {
        var book = await models.GetInstanceById<SoftReserveBook>(context.Workspace.Value).WaitAsync(cancellationToken);
        if (book?.Entries is not { Length: > 0 } entries) return null;
        var rows = entries.OrderBy(entry => entry.Details.Key.OwnerId.Value).ThenBy(entry => entry.Details.Key.WeekOf)
            .ThenBy(entry => entry.Details.Key.Raid, StringComparer.Ordinal).ThenBy(entry => entry.Details.Key.ItemId)
            .ThenBy(entry => entry.Details.Key.ItemName, StringComparer.Ordinal).Select(entry => new SoftReserveBackup(entry.Details, entry.NotedAt)).ToArray();
        return JsonSerializer.SerializeToElement(rows, context.Json);
    }

    // The reader of the file, kept from Bind, which always runs before the typed check.
    JsonSerializerOptions? _reading;

    // Binds as the legacy deserialization did; a failure refuses the file as unreadable.
    public void Bind(JsonElement value, JsonSerializerOptions json)
    {
        _reading = Reading(json);
        value.Deserialize<SoftReserveBackup[]>(_reading);
    }

    public string? Validate(JsonElement value, BackupValidationPhase phase) =>
        phase == BackupValidationPhase.Typed && _reading is not null && value.Deserialize<SoftReserveBackup[]>(_reading) is { } entries && !Valid(entries)
            ? "The file contains invalid or duplicate soft reserves."
            : null;

    public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side) =>
        [.. (value.Deserialize<SoftReserveBackup[]>(Reading(side.Json)) ?? []).Where(row => row?.Details?.Key is not null).Select(row => new BackupEntry(
            row.Details.Key.OwnerId.Value,
            JsonSerializer.Serialize(row.Details.Key.Identity() with { OwnerId = CharacterId.NotSet }, side.Json),
            JsonSerializer.Serialize(row with { Details = row.Details.Normalized() with { Key = row.Details.Key.Identity() with { OwnerId = CharacterId.NotSet } } }, side.Json),
            JsonSerializer.SerializeToElement(row, side.Json)))];

    public JsonElement Merge(IEnumerable<BackupEntry> selected) => JsonSerializer.SerializeToElement(selected.Select(row => row.Value));

    public Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
        JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken) => Task.FromResult<ValidationResult?>(null);

    public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context)
    {
        if (value.Deserialize<SoftReserveBackup[]>(Reading(context.Json)) is not { Length: > 0 } entries) return new([], 0, string.Empty) { Summaries = [] };
        if (!Valid(entries)) return Refused($"The soft reserves section {Invalid}");

        var events = new List<EventForEventSourceId>();
        var seen = new HashSet<SoftReserveKey>();
        var restored = 0;
        foreach (var entry in entries)
        {
            var owner = context.Entered(entry.Details.Key.OwnerId.Value);
            if (owner is null || context.IsRetiredHere(owner) || context.IsLinkedAway(entry.Details.Key.OwnerId.Value)) continue;
            if (entry.Details.Key.ItemId is { } itemId && !context.ItemInfo(itemId))
            {
                // A new import cannot tell the item from nothing; a merge leaves the entry out without a warning.
                if (!context.IsMerge) return Refused($"A soft reserve item {Invalid}");
                continue;
            }

            var details = entry.Details.Normalized();
            details = details with { Key = details.Key with { OwnerId = owner } };
            if (!seen.Add(details.Key.Identity())) return Refused($"The soft reserves section {Invalid}");
            events.Add(new(context.Workspace, new SoftReserveSet(details, entry.NotedAt)));
            restored++;
        }

        // The row is restored plus left out; the legacy path warned about none of the left-out entries.
        return new(events, 0, string.Empty) { Summaries = [new(Name, restored, entries.Length - restored)] };
    }

    static BackupSectionPlan Refused(string text) => new([], 0, string.Empty) { Refusal = text, Summaries = [] };

    static JsonSerializerOptions Reading(JsonSerializerOptions json) => new(json) { PropertyNameCaseInsensitive = true };

    // Legacy SoftReserveExport.Valid.
    static bool Valid(SoftReserveBackup[] entries)
    {
        var seen = new HashSet<SoftReserveKey>();
        return entries.Length <= SoftReserveBook.MaximumEntries && entries.All(entry => entry is { Details: { } details } &&
            details.IsValid() && entry.NotedAt > DateTimeOffset.UnixEpoch && seen.Add(details.Key.Identity()));
    }
}
