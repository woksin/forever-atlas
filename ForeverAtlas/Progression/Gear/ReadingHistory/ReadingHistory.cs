using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Progression.Gear.ReadingHistory;

/// <summary>Distinct complete equipment readings on one character stream, oldest first.</summary>
[ReadModel]
public record CharacterGearHistory(CharacterId Id, WorkspaceId WorkspaceId, IReadOnlyList<RetainedGearVersion> Versions)
{
    internal const int MaximumVersions = 50;

    public DateTimeOffset? EquipmentReadAt { get; init; }
    public DateTimeOffset? IdentityReadAt { get; init; }
    public ImportBatchId? IdentityBatch { get; init; }
    public int? ObservedLevel { get; init; }

    public static CharacterGearHistory Reduce(CharacterObserved observed, CharacterGearHistory? current, EventContext context) =>
        (current ?? new(new CharacterId(Guid.Parse(context.EventSourceId.Value)), observed.WorkspaceId, [])) with
        {
            IdentityReadAt = observed.ObservedAt,
            IdentityBatch = observed.ImportBatchId,
            ObservedLevel = observed.Level is > 0 ? observed.Level : null
        };

    public static CharacterGearHistory? Reduce(EquipmentObserved observed, CharacterGearHistory? current)
    {
        if (current is null || observed.Completeness != SectionCompleteness.Complete) return current;

        // Ignore stale and same-time reads. An unchanged complete reading still advances the observation frontier:
        // inserting an older change could otherwise invent a swap after that unchanged reading was coalesced.
        if (observed.ObservedAt is not { } at || at <= current.EquipmentReadAt) return current;

        var version = new RetainedGearVersion(at, at, current.LevelAt(at, observed.ImportBatchId), EquippedSlots(observed));
        return current with
        {
            EquipmentReadAt = at,
            Versions = current.Versions.Count > 0 && version.HasSameEquipment(current.Versions[^1])
                ? [.. current.Versions.SkipLast(1), current.Versions[^1] with { LastReadAt = at }]
                : [.. current.Versions.TakeLast(MaximumVersions - 1), version]
        };
    }

    public static CharacterGearHistory? Reduce(CharacterRemovedWithWorkspace removed, CharacterGearHistory? current) => null;

    // The addon reads identity at login and level-up, and gear at every change. So within one import the last
    // identity reading at or before the gear reading holds its level; a later one may already be a level higher.
    int? LevelAt(DateTimeOffset at, ImportBatchId batch) => IdentityReadAt <= at && IdentityBatch == batch ? ObservedLevel : null;

    static GearVersionItem[] EquippedSlots(EquipmentObserved observed) =>
        observed.Slots.Where(slot => slot.Slot is >= 0 and < ExportedEquipment.MaximumObservedSlots && slot.ItemId > 0)
            .DistinctBy(slot => slot.Slot).OrderBy(slot => slot.Slot)
            .Select(slot => new GearVersionItem(new(slot.Slot), new(slot.ItemId), slot.ItemLevel is > 0 ? slot.ItemLevel : null)).ToArray();
}

[ReadModel]
public record CharacterGearTimeline(CharacterId Id, WorkspaceId WorkspaceId, IReadOnlyList<GearVersion> Versions)
{
    public static ISubject<IEnumerable<CharacterGearTimeline>> GearHistoryForCharacter(WorkspaceId workspaceId, CharacterId characterId, IReadModels models) =>
        models.Observe<CharacterDetail>(row => row.Id == characterId && row.WorkspaceId == workspaceId && row.RetiredAt == null)
            .Select(characters => characters.Any()).DistinctUntilChanged()
            .Select(active => active ? ObserveHistory(workspaceId, characterId, models) : Observable.Return<IEnumerable<CharacterGearTimeline>>([]))
            .Switch().AsLiveQuery();

    static IObservable<IEnumerable<CharacterGearTimeline>> ObserveHistory(WorkspaceId workspaceId, CharacterId characterId, IReadModels models) =>
        LinkedObservations.ObserveFor(characterId, models,
            ids => models.Observe<CharacterGearHistory>(row => row.WorkspaceId == workspaceId && ids.Contains(row.Id)), row => row.Id,
            rows => Combine(characterId, rows))
            .Select(rows => rows.Select(row => new CharacterGearTimeline(row.Id, row.WorkspaceId,
                [.. row.Versions.Select(version => new GearVersion(version.ObservedAt, version.Level, version.Slots))])));

    static CharacterGearHistory? Combine(CharacterId id, CharacterGearHistory[] members)
    {
        // A foreign or missing primary character must not return an alias's history in its place.
        if (members.FirstOrDefault(row => row.Id == id) is not { } kept) return null;

        // ObserveFor orders the kept character first, then aliases by id. At equal times choose one reading,
        // not a sequence of swaps between readings whose relative order is unknown.
        // The last time a version was read counts too: another member's change may fall between its two times.
        var ordered = members.SelectMany(row => row.Versions)
            .SelectMany(version => new[] { version, version with { ObservedAt = version.LastReadAt, Level = null } })
            .DistinctBy(version => version.ObservedAt).OrderBy(version => version.ObservedAt);
        var versions = new List<RetainedGearVersion>();
        foreach (var version in ordered)
        {
            if (versions.Count == 0 || !version.HasSameEquipment(versions[^1])) versions.Add(version);
        }
        return kept with { Versions = [.. versions.TakeLast(CharacterGearHistory.MaximumVersions)] };
    }
}

/// <summary>One stored version: first read at <paramref name="ObservedAt"/> and last read unchanged at <paramref name="LastReadAt"/>.</summary>
public record RetainedGearVersion(DateTimeOffset ObservedAt, DateTimeOffset LastReadAt, int? Level, IReadOnlyList<GearVersionItem> Slots)
{
    internal bool HasSameEquipment(RetainedGearVersion other) =>
        Slots.Select(item => (item.Slot, item.ItemId)).SequenceEqual(other.Slots.Select(item => (item.Slot, item.ItemId)));
}

public record GearVersion(DateTimeOffset ObservedAt, int? Level, IReadOnlyList<GearVersionItem> Slots);

public record GearVersionItem(GearSlot Slot, ItemKey ItemId, int? ItemLevel);
