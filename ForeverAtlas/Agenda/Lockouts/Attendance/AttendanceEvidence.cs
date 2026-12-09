using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Agenda.Lockouts.Attendance;

/// <summary>Retains dated own-addon captures, including earlier saved lists replaced in the lockout matrix.</summary>
[ReadModel]
public record RaidAttendanceEvidence(
    CharacterId Id, WorkspaceId WorkspaceId, ImportBatchId? OwnBatch, RaidAttendanceCapture[] Captures)
{
    internal const string AddonSource = "forever-atlas-addon";

    public static RaidAttendanceEvidence? Reduce(WorkspaceItemRemoved _, RaidAttendanceEvidence? current) => null;
    public static RaidAttendanceEvidence? Reduce(CharacterRemovedWithWorkspace _, RaidAttendanceEvidence? current) => null;

    public static RaidAttendanceEvidence? Reduce(CharacterObserved observed, RaidAttendanceEvidence? current, EventContext context)
    {
        var id = new CharacterId(Guid.Parse(context.EventSourceId.Value));
        // Linked imports may append to the kept stream. A capture still belongs only to the originating character.
        if (observed.IsDemo || CharacterId.For(observed.WorkspaceId, observed.AccountAlias, observed.SourceCharacterKey) != id)
            return current is null ? null : current with { OwnBatch = null };

        return current is null
            ? new(id, observed.WorkspaceId, observed.ImportBatchId, [])
            : current with { OwnBatch = observed.ImportBatchId };
    }

    public static RaidAttendanceEvidence? Reduce(LockoutsObserved observed, RaidAttendanceEvidence? current)
    {
        if (current is null || !current.IsOwnAddonBatch(observed.ImportBatchId, observed.Source)) return current;
        if (observed.Completeness == SectionCompleteness.Unknown) return current;
        if (observed.ObservedAt is not { } at || at <= DateTimeOffset.UnixEpoch) return current;

        var samples = observed.Instances.Where(row => ActiveRaidLockout(row, at))
            .Select(row => new RaidAttendanceCapture(at, new(row.Name.Trim(), null, row.DifficultyId, Clean(row.Difficulty))));
        // An empty or partial list still establishes a capture, not absence or missed attendance.
        return current.Add(samples.DefaultIfEmpty(new RaidAttendanceCapture(at)));
    }

    public static RaidAttendanceEvidence? Reduce(InstanceEntriesObserved observed, RaidAttendanceEvidence? current)
    {
        if (current is null || current.WorkspaceId != observed.WorkspaceId) return current;
        if (!current.IsOwnAddonBatch(observed.ImportBatchId, observed.Source)) return current;

        // Use individual entry times, not the partial log's section timestamp. Repeated rows keep their first observation.
        var known = current.Captures.Select(capture => capture.EntryRecordId).OfType<string>().ToHashSet(StringComparer.Ordinal);
        var samples = observed.Entries.Where(entry => entry.EntryInstant() > DateTimeOffset.UnixEpoch && known.Add(entry.RecordId));
        return current.Add(samples.Select(EntryCapture));
    }

    bool IsOwnAddonBatch(ImportBatchId batch, SourceName source) => OwnBatch == batch && source.Value == AddonSource;

    static bool ActiveRaidLockout(ObservedLockout row, DateTimeOffset at) =>
        row.Raid == true && (row.Locked || row.Extended == true) && EndsAfterCapture(row.ResetsAt, at) && !string.IsNullOrWhiteSpace(row.Name);

    static bool EndsAfterCapture(DateTimeOffset? resetsAt, DateTimeOffset at) => resetsAt is null || resetsAt > at;

    RaidAttendanceEvidence Add(IEnumerable<RaidAttendanceCapture> captures) =>
        this with { Captures = [.. Captures.Union(captures)] };

    static RaidAttendanceCapture EntryCapture(ObservedInstanceEntry entry) => new(entry.EntryInstant(),
        entry.Raid == true ? new(Clean(entry.Name), entry.InstanceId, entry.DifficultyId, Clean(entry.Difficulty)) : null, entry.RecordId);

    static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

public record RaidAttendanceCapture(DateTimeOffset At, CapturedRaid? Raid = null, string? EntryRecordId = null);

public record CapturedRaid(string? Name, int? InstanceId, int? DifficultyId, string? Difficulty);
