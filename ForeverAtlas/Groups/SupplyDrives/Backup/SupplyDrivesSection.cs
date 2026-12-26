using System.Text.Json;
using System.Text.Json.Serialization;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Groups.Members;
using ForeverAtlas.Groups.SupplyDrives.Closing;
using ForeverAtlas.Groups.SupplyDrives.HandIns.Recording;
using ForeverAtlas.Groups.SupplyDrives.Listing;
using ForeverAtlas.Groups.SupplyDrives.Needs.Adding;
using ForeverAtlas.Groups.SupplyDrives.Promises.Recording;
using ForeverAtlas.Groups.SupplyDrives.Starting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Groups.SupplyDrives.Backup;

internal sealed class SupplyDrivesSection(IReadModels models) : IWorkspaceBackupSection
{
    static readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web);

    public string Name => "supplyDrives";
    public int MaximumEntries => SupplyDriveInput.MaxDrives;
    public IReadOnlyList<string> DependsOn => [];
    public WorkspaceBackupPosition Position => new(Restore: 650, Compare: -1, NotMerged: 190);
    public IReadOnlyList<BackupMergeGroup> MergeGroups => [];
    public IReadOnlyList<BackupCapRule> CapRules =>
    [
        new([Name], MaximumEntries, 2130), new([Name, "*", "needs"], SupplyDriveInput.MaxNeeds, 2140),
        new([Name, "*", "entries"], SupplyDriveInput.MaxEntries, 2150),
    ];

    public async Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken)
    {
        if (context.IsDemo || context.Audience is not (BackupAudience.StoredBackup or BackupAudience.PrivateExport)) return null;
        var book = await models.GetInstanceById<SupplyDriveBook>(context.Workspace.Value).WaitAsync(cancellationToken);
        return book is { Drives.Length: > 0 } ? JsonSerializer.SerializeToElement(book.Drives.Select(SupplyDriveBackup.From).ToArray(), _json) : null;
    }

    public string? Validate(JsonElement value, BackupValidationPhase phase) => null;
    public void Bind(JsonElement value, JsonSerializerOptions json) => value.Deserialize<SupplyDriveBackup[]>(_json);
    public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side) => [];
    public JsonElement Merge(IEnumerable<BackupEntry> selected) => JsonSerializer.SerializeToElement(Array.Empty<SupplyDriveBackup>());

    public Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
        JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken) => Task.FromResult<ValidationResult?>(null);

    public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context)
    {
        if (context.IsMerge) return new([], 0, "");
        var drives = value.Deserialize<SupplyDriveBackup[]>(_json);
        if (!SupplyDriveBackup.Valid(drives))
            return new([], 0, "") { Refusal = "The supply drives section is not something Forever Atlas would have exported, so nothing was imported." };
        var events = drives!.SelectMany(drive => drive.Events(context.Workspace)).ToArray();
        if (context.CheckEventBudget(events.Length) is { } refusal) return new([], 0, "") { Refusal = refusal };
        return new(events, 0, "") { Summaries = [new(Name, drives!.Length, 0)] };
    }
}

// Entries are the live ones in recorded order. Withdrawn entries, removed lines and member labels stay behind.
internal record SupplyDriveBackup(Guid Id, string Name, string Date, [property: JsonRequired] bool Closed, SupplyNeedBackup[] Needs, SupplyEntryBackup[] Entries)
{
    internal static SupplyDriveBackup From(SupplyDrive drive) => new(drive.Id.Value, drive.Name, drive.Date, drive.Closed,
        [.. drive.Needs.Select(need => new SupplyNeedBackup(need.Id.Value, need.ItemId, need.Amount))],
        [.. drive.Entries.Where(entry => !entry.Withdrawn)
            .Select(entry => new SupplyEntryBackup(entry.Id.Value, entry.NeedId.Value, entry.MemberId.Value, entry.Kind, entry.Amount))]);

    // The book finds lines and entries by id across all drives, so their ids must be unique in the whole section.
    internal static bool Valid(SupplyDriveBackup[]? drives) => drives is { Length: <= SupplyDriveInput.MaxDrives } &&
        drives.All(drive => drive?.Valid() == true) && Unique(drives.Select(drive => drive.Id)) &&
        Unique(drives.SelectMany(drive => drive.Needs).Select(need => need.Id)) &&
        Unique(drives.SelectMany(drive => drive.Entries).Select(entry => entry.Id));

    bool Valid() => SupplyDriveInput.ValidName(Name) && Name == Name.Trim() && SupplyDriveInput.ValidDate(Date) &&
        Needs is { Length: <= SupplyDriveInput.MaxNeeds } &&
        Needs.All(need => need is { ItemId: > 0 } && SupplyDriveInput.ValidAmount(need.Amount)) &&
        Needs.Select(need => need.ItemId).Distinct().Count() == Needs.Length &&
        Entries is { Length: <= SupplyDriveInput.MaxEntries } &&
        Entries.All(entry => entry is not null && entry.MemberId != Guid.Empty && Enum.IsDefined(entry.Kind) &&
            SupplyDriveInput.ValidAmount(entry.Amount) && Needs.Any(need => need.Id == entry.NeedId));

    static bool Unique(IEnumerable<Guid> ids)
    {
        var seen = new HashSet<Guid> { Guid.Empty };
        return ids.All(seen.Add);
    }

    // Restored member ids are detached from the local member store. One old member id gives one new id in every drive, so the sums per member stay equal.
    internal IEnumerable<EventForEventSourceId> Events(WorkspaceId workspace)
    {
        Guid Restored(string kind, Guid id) => ObservationIdentifier.For(kind, workspace, id.ToString("D"));
        SupplyNeedId Need(Guid id) => new(Restored("restored-supply-need", id));
        var drive = new SupplyDriveId(Restored("restored-supply-drive", Id));
        yield return new(workspace, new SupplyDriveStarted(workspace, drive, Name, Date));
        foreach (var need in Needs) yield return new(workspace, new SupplyNeedAdded(workspace, drive, Need(need.Id), need.ItemId, need.Amount));
        foreach (var entry in Entries)
        {
            var id = new SupplyEntryId(Restored("restored-supply-entry", entry.Id));
            var member = new GroupMemberId(Restored("restored-supply-member", entry.MemberId));
            yield return new(workspace, entry.Kind == SupplyEntryKind.Promise
                ? new SupplyPromised(workspace, drive, Need(entry.NeedId), id, member, entry.Amount)
                : new SupplyHandedIn(workspace, drive, Need(entry.NeedId), id, member, entry.Amount));
        }

        if (Closed) yield return new(workspace, new SupplyDriveClosed(workspace, drive));
    }
}

internal record SupplyNeedBackup(Guid Id, int ItemId, int Amount);
internal record SupplyEntryBackup(Guid Id, Guid NeedId, Guid MemberId, [property: JsonRequired] SupplyEntryKind Kind, int Amount);
