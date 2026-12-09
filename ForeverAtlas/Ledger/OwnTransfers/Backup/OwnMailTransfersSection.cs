using System.Text.Json;
using System.Text.Json.Serialization;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.ReadModels;
using Cratis.DependencyInjection;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Exporting;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Ledger.OwnTransfers.Backup;

/// <summary>Completed own-character mail transfers: historical evidence of a full backup, never merged. Shadowed until the central step is released.</summary>
[Scoped]
public sealed class OwnMailTransfersSection(IReadModels models) : IWorkspaceBackupSection
{
    const string Invalid = "is not something Forever Atlas would have exported, so nothing was imported.";

    static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };

    public string Name => "ownMailTransfers";

    // Legacy WorkspaceImportLimits.MaxOwnMailTransfers.
    public int MaximumEntries => WorkspaceImportLimits.MaxOwnMailTransfers;

    public IReadOnlyList<string> DependsOn => ["characterIdentities", "characterIdentityDecisions"];

    // Restore step 370 only: no compare (the merge reports it as not merged), admission, shape or typed check.
    public WorkspaceBackupPosition Position => new(Restore: 370, Compare: -1, NotMerged: 20);

    // Not merged: a merge only reports the section, so there is nothing for the player to choose.
    public IReadOnlyList<BackupMergeGroup> MergeGroups => [];

    // Legacy _caps indexes 149 and 152 (64 and 67 after the 85 snapshot caps) times ten: the list, then the receipt's items.
    public IReadOnlyList<BackupCapRule> CapRules =>
    [
        new(["ownMailTransfers"], MaximumEntries, 1490),
        new(["ownMailTransfers", "*", "receipt", "items"], OwnMailReceipt.MaximumItems, 1520)
    ];

    public async Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken)
    {
        var workspace = context.Workspace;
        var rows = (await models.Current<OwnMailTransfer>(transfer => transfer.WorkspaceId == workspace).WaitAsync(cancellationToken))
            .OrderBy(transfer => transfer.Receipt.CompletedAt).ThenBy(transfer => transfer.Id.Value)
            .Select(OwnMailTransferExport.From).ToArray();
        return rows.Length == 0 ? null : JsonSerializer.SerializeToElement(rows, Json);
    }

    public string? Validate(JsonElement value, BackupValidationPhase phase) => null;

    // The legacy file deserialization: a malformed row makes the whole file unreadable.
    public void Bind(JsonElement value, JsonSerializerOptions json) => value.Deserialize<OwnMailTransferExport[]>(json);

    // Not a configurable section of the selective merge.
    public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side) => [];

    public JsonElement Merge(IEnumerable<BackupEntry> selected) => JsonSerializer.SerializeToElement(Array.Empty<OwnMailTransferExport>(), Json);

    public Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
        JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken) => Task.FromResult<ValidationResult?>(null);

    public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context)
    {
        // A merge does not take it.
        if (context.IsMerge) return Nothing;
        if (value.ValueKind != JsonValueKind.Array) throw new JsonException();
        var length = value.GetArrayLength();
        if (length == 0) return Nothing;
        if (length > MaximumEntries) return Refused($"The completed own mail transfers section {Invalid}");
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var events = new List<EventForEventSourceId>();
        foreach (var item in value.EnumerateArray())
        {
            var row = item.ValueKind == JsonValueKind.Object ? item.Deserialize<OwnMailTransferExport>(Json) : null;
            if (row?.Receipt is not { } receipt || !receipt.IsValid() || context.Character(row.Sender) is not { } sender ||
                context.Character(row.Recipient) is not { } recipient || sender == recipient || !seen.Add(receipt.RecordId))
                return Refused($"A completed own mail transfer {Invalid}");
            events.Add(new OwnMailTransferCompleted(context.Workspace, sender, recipient, receipt).OnStream());
            if (context.CheckEventBudget(events.Count) is { } tooMany) return Refused(tooMany);
        }

        return new(events, 0, "ownMailTransferCharacterUnavailable");
    }

    // Legacy adds no summary row when nothing is restored (a merge, an empty array).
    static BackupSectionPlan Nothing => new([], 0, "ownMailTransferCharacterUnavailable") { Summaries = [] };

    static BackupSectionPlan Refused(string refusal) => new([], 0, "ownMailTransferCharacterUnavailable") { Refusal = refusal };

}
