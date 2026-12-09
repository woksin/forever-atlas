using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Inventory.ItemTimeline.Reviewing;

/// <summary>Comparable item counts and nearby evidence, derived without attributing a count change to an action.</summary>
[ReadModel]
public record ItemTimeline(WorkspaceId WorkspaceId, int ItemId, bool IsDemo, int SampleLimit, ItemTimelineSeries[] Series)
{
    public static ISubject<IEnumerable<ItemTimeline>> ItemTimelineForItem(
        WorkspaceId workspaceId, ItemKey itemId, IReadModels models, TimeProvider clock) =>
        (workspaceId is null || workspaceId == WorkspaceId.NotSet || itemId is null or { Value: <= 0 }
            ? Observable.Return<IEnumerable<ItemTimeline>>([])
            : models.Observe<WorkspaceContents>(row => row.Id == workspaceId && !row.IsDeleted)
                .Select(rows => rows.FirstOrDefault()?.IsDemo).DistinctUntilChanged()
                .Select(demo => demo is { } isDemo ? Observe(workspaceId, itemId.Value, isDemo, models, clock)
                    : Observable.Return<IEnumerable<ItemTimeline>>([])).Switch())
            .AsLiveQuery();

    static IObservable<IEnumerable<ItemTimeline>> Observe(WorkspaceId workspaceId, int itemId, bool isDemo, IReadModels models, TimeProvider clock) =>
        Observable.CombineLatest(
            models.Observe<CharacterDetail>(row => row.WorkspaceId == workspaceId && row.IsDemo == isDemo),
            models.Observe<InventoryCountHistory>(row => row.WorkspaceId == workspaceId && row.IsDemo == isDemo),
            isDemo ? Observable.Return(Array.Empty<ItemTimelineMovement>()) : ItemTimelineMovement.Observe(workspaceId, itemId, models),
            (roster, history, movements) => Compose(workspaceId, itemId, isDemo, roster, history, movements, clock.GetUtcNow()));

    static IEnumerable<ItemTimeline> Compose(WorkspaceId workspaceId, int itemId, bool isDemo, IEnumerable<CharacterDetail> roster,
        IEnumerable<InventoryCountHistory> history, ItemTimelineMovement[] movements, DateTimeOffset now)
    {
        var characters = roster.ToDictionary(row => row.Id);
        var byOrigin = history.SelectMany(row => row.Series).ToLookup(series => series.Origin);
        var evidence = movements.ToLookup(movement => movement.CharacterId);
        var series = characters.Values.Where(row => row.RetiredAt is null)
            .OrderBy(row => row.Name.Value, StringComparer.Ordinal).ThenBy(row => row.Id.Value)
            .SelectMany(owner => LinkedObservations.Members(owner.Id, characters.Values).SelectMany(id => byOrigin[id]
                .GroupBy(entry => (entry.Location, entry.Source))
                .OrderBy(group => group.Key.Location).ThenBy(group => group.Key.Source, StringComparer.Ordinal)
                .Select(group => BuildSeries(owner, characters[id], group.Key.Location, group.Key.Source,
                    group.SelectMany(entry => entry.Samples), itemId, evidence[id], now))))
            .OfType<ItemTimelineSeries>();
        return [new(workspaceId, itemId, isDemo, InventoryCountSeries.SampleLimit, [.. series])];
    }

    static ItemTimelineSeries? BuildSeries(CharacterDetail owner, CharacterDetail observed, ItemTimelineLocation location, string source,
        IEnumerable<InventoryCountSample> observations, int itemId, IEnumerable<ItemTimelineMovement> movements, DateTimeOffset now)
    {
        var samples = InventoryCountSeries.Recent(observations.Where(sample => sample.At <= now))
            .Select(sample => ReadCount(sample, itemId)).ToArray();
        if (!samples.Any(sample => sample.Quantity > 0)) return null;

        var rows = samples.Select((current, index) => ApplyChange(current, samples.ElementAtOrDefault(index + 1), location, movements));
        return new(observed.Id, owner.Name.Value, owner.ClientBuild?.Realm, observed.Id == owner.Id ? null : observed.Name.Value,
            location, source, [.. rows]);
    }

    static ItemTimelineRow ReadCount(InventoryCountSample sample, int itemId)
    {
        var quantity = sample.Counts.FirstOrDefault(count => count.ItemId == itemId)?.Quantity;
        if (!sample.Conflicting && sample.Completeness == SectionCompleteness.Complete) quantity ??= 0;
        return new(sample.At, sample.Completeness, sample.Conflicting, quantity, null, null, false, [], 0);
    }

    static ItemTimelineRow ApplyChange(ItemTimelineRow current, ItemTimelineRow? previous, ItemTimelineLocation location,
        IEnumerable<ItemTimelineMovement> movements)
    {
        if (!Complete(current) || previous is null || !Complete(previous)) return current;

        var compared = current with { Delta = current.Quantity!.Value - previous.Quantity!.Value, ComparedWith = previous.At };
        return compared.Delta == 0 ? compared : WithEvidence(compared, location, movements);
    }

    static ItemTimelineRow WithEvidence(ItemTimelineRow comparison, ItemTimelineLocation location, IEnumerable<ItemTimelineMovement> movements)
    {
        const int evidenceLimit = 8;
        var nearby = movements.Where(movement => movement.Evidence.At > comparison.ComparedWith && movement.Evidence.At <= comparison.At).ToArray();
        var candidates = nearby.Where(movement => movement.DeltaAt(location) is not null).Take(2).ToArray();
        var match = candidates.Length == 1 && candidates[0].DeltaAt(location) == comparison.Delta ? candidates[0] : null;
        return comparison with
        {
            HasPossibleMatch = match is not null,
            Evidence = [.. nearby.OrderByDescending(movement => movement == match).ThenByDescending(movement => movement.Evidence.At)
                .Take(evidenceLimit).Select(movement => movement.Evidence with { IsPossibleMatch = movement == match })],
            MoreEvidence = Math.Max(0, nearby.Length - evidenceLimit)
        };
    }

    static bool Complete(ItemTimelineRow row) => row is { Completeness: SectionCompleteness.Complete, Quantity: not null, Conflicting: false };
}

public record ItemTimelineSeries(CharacterId ObservedCharacterId, string Character, string? Realm, string? Alias,
    ItemTimelineLocation Location, string Source, ItemTimelineRow[] Rows);

public record ItemTimelineRow(DateTimeOffset At, SectionCompleteness Completeness, bool Conflicting, long? Quantity,
    long? Delta, DateTimeOffset? ComparedWith, bool HasPossibleMatch, ItemTimelineEvidence[] Evidence, int MoreEvidence);

public record ItemTimelineEvidence(ItemTimelineEvidenceKind Kind, DateTimeOffset At, long? Quantity, bool IsPossibleMatch = false);
