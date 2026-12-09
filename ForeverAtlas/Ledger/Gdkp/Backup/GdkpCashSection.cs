using System.Text.Json;
using System.Text.Json.Serialization;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.ReadModels;
using Cratis.DependencyInjection;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Ledger.Entries;
using ForeverAtlas.Ledger.Gdkp.Recording;
using ForeverAtlas.Ledger.Reconciliation;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Exporting;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Ledger.Gdkp.Backup;

/// <summary>The player-entered GDKP movements of a workspace backup (ADR 0208). Shadowed until the central step is released.</summary>
[Scoped]
public sealed class GdkpCashSection(IReadModels models) : IWorkspaceBackupSection
{
    const string Invalid = "is not something Forever Atlas would have exported, so nothing was imported.";
    const string CharacterUnavailable = "gdkpCashCharacterUnavailable";

    static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };

    public string Name => "gdkpCash";

    // Legacy WorkspaceImportLimits.MaxGdkpCash.
    public int MaximumEntries => WorkspaceImportLimits.MaxGdkpCash;

    // Publishes the restored cash ids that opportunityLedgerLinks resolves; it declares the dependency, not this section.
    public IReadOnlyList<string> DependsOn => ["characterIdentities", "characterIdentityDecisions"];

    // Restore step 360, compare step 460, no admission, no shape or typed check (legacy Plan list, Compare order and Refuse).
    public WorkspaceBackupPosition Position => new(Restore: 360, Compare: 460);

    // Legacy _caps index 145 (60 after the 85 snapshot caps) times ten.
    public IReadOnlyList<BackupCapRule> CapRules => [new(["gdkpCash"], MaximumEntries, 1450)];

    public async Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken)
    {
        var workspace = context.Workspace;
        var rows = (await models.Current<LedgerEntry>(entry => entry.WorkspaceId == workspace && entry.Category == LedgerCategory.Gdkp && !entry.IsVoided)
            .WaitAsync(cancellationToken)).OrderBy(entry => entry.HappenedAt).ThenBy(entry => entry.Id.Value)
            .Select(GdkpCashExport.From).ToArray();
        return rows.Length == 0 ? null : JsonSerializer.SerializeToElement(rows, Json);
    }

    public string? Validate(JsonElement value, BackupValidationPhase phase) => null;

    // The legacy file deserialization: a malformed row makes the whole file unreadable.
    public void Bind(JsonElement value, JsonSerializerOptions json) => value.Deserialize<GdkpCashExport[]>(json);

    // The ids the workspace already indexed, including removed entries, which still own their stream.
    // Read from the merge command's guarded snapshot, the one the append is protected by.
    public Task<object?> LoadDestination(BackupDestination destination, CancellationToken cancellationToken) =>
        Task.FromResult<object?>((destination.Guarded.Get<WorkspaceContents>()?.GdkpCashIds ?? []).Select(id => id.Value).ToHashSet());

    // Pair equal movements before comparing changed amounts; rows carry no character so they are matched as plain rows.
    public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side) => value.EnumerateArray().Select(item =>
    {
        var row = item.Deserialize<GdkpCashExport>(Json)!;
        return new BackupEntry(null, Text(side.Who(row.CharacterId), row.RaidDate, Normalised(row.Raid), row.Direction), Text(row.Raid.Trim(), row.Copper), item);
    }).ToArray();

    public JsonElement Merge(IEnumerable<BackupEntry> selected) => JsonSerializer.SerializeToElement(selected.Select(entry => entry.Value));

    public Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
        JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken) => Task.FromResult<ValidationResult?>(null);

    public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context)
    {
        var indexed = context.Preload as HashSet<Guid> ?? [];
        if (value.ValueKind != JsonValueKind.Array) throw new JsonException();
        if (value.GetArrayLength() > MaximumEntries) return Refused($"The GDKP cash section {Invalid}");
        var seen = new HashSet<Guid>();
        var events = new List<EventForEventSourceId>();
        var published = new Dictionary<string, string>(StringComparer.Ordinal);
        var unavailable = 0;
        var restored = 0;
        foreach (var item in value.EnumerateArray())
        {
            var row = item.ValueKind == JsonValueKind.Object ? item.Deserialize<GdkpCashExport>(Json) : null;
            if (row is null || !IsValid(row) || !seen.Add(row.Id)) return Refused($"A GDKP cash entry {Invalid}");
            LedgerEntryId id = ObservationIdentifier.For("imported-gdkp-cash", context.Workspace, context.Old(row.Id));
            // A removed row still owns its stream, so only genuinely new ids are restored. An indexed row is not published: the
            // links section resolves it through the destination's own cash and aliases, never to a voided entry.
            if (indexed.Contains(id.Value)) continue;

            var owner = row.CharacterId is { } old ? context.Entered(old) : null;
            if (row.CharacterId is not null && !(owner is not null && !context.IsLinkedAway(row.CharacterId) && !context.IsRetiredHere(owner)))
            {
                unavailable++;
                continue;
            }
            var recorded = new GdkpCashRecorded(context.Workspace, owner, new(row.Raid.Trim()), new(row.RaidDate), row.Direction, new(row.Copper));
            events.AddRange(recorded.On(id));
            restored++;
            // Published only for rows this restore emits cash events for.
            published[CashFlowKeys.Gdkp(row.Id)] = CashFlowKeys.Gdkp(id.Value);
            if (context.CheckEventBudget(events.Count) is { } tooMany) return Refused(tooMany);
        }

        // Legacy summary: rows restored and rows - restored (indexed or unavailable); an empty array reports nothing.
        var rows = value.GetArrayLength();
        return new(events, 0, CharacterUnavailable)
        {
            Published = published,
            Summaries = rows > 0 ? [new(Name, restored, rows - restored)] : [],
            Warnings = unavailable > 0 ? new Dictionary<string, int> { [CharacterUnavailable] = unavailable } : new Dictionary<string, int>()
        };
    }

    static BackupSectionPlan Refused(string refusal) => new([], 0, CharacterUnavailable) { Refusal = refusal };

    static bool IsValid(GdkpCashExport row) =>
        row.Id != Guid.Empty && row.CharacterId != Guid.Empty && Enum.IsDefined(row.Direction) && row.Raid is not null && row.RaidDate is not null &&
        GdkpCash.ValidRaid(new(row.Raid)) && GdkpRaidDate.IsValid(new(row.RaidDate)) && GdkpCash.ValidAmount(new(row.Copper));

    static string Text(params object?[] parts) => JsonSerializer.Serialize(parts);

    // Names are the same when they read the same: case and spacing do not make a second entry.
    static string Normalised(string? name) =>
        string.Join(' ', (name ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).ToUpperInvariant();

}
