using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Performance.History;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Characters.Talents.SpecSnapshot;
using ForeverAtlas.Exporting;
using ForeverAtlas.Progression.CombatLogs.Listing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Characters.Performance.Reading;

[ReadModel]
public record PerformanceReading(CharacterId Id, WorkspaceId WorkspaceId, DateTimeOffset FileModifiedAt, PerformancePoint[] Points)
{
    [NotAnExport("Reads a character's personal performance history for the roster view.")]
    public static ISubject<IEnumerable<PerformanceReading>> PerformanceHistoryForCharacter(
        WorkspaceId workspaceId, CharacterId characterId, string timeZoneId, IReadModels models)
    {
        if (string.IsNullOrWhiteSpace(timeZoneId) || !TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out var zone))
            return Observable.Return<IEnumerable<PerformanceReading>>([]).AsLiveQuery();

        return models.Observe<WorkspaceContents>(row => row.Id == workspaceId && !row.IsDeleted && !row.IsDemo)
            .Select(workspaces => workspaces.Any(workspace => WorkspaceContents.OwnsCharacter(workspace, characterId)) ? Observe(workspaceId, characterId, zone, models) :
                Observable.Return<IEnumerable<PerformanceReading>>([])).Switch().AsLiveQuery();
    }

    static IObservable<IEnumerable<PerformanceReading>> Observe(WorkspaceId workspaceId, CharacterId id, TimeZoneInfo zone, IReadModels models) =>
        Observable.CombineLatest(
            models.Observe<PerformanceHistory>(row => row.WorkspaceId == workspaceId && row.Id == id),
            models.Observe<CharacterDetail>(row => row.WorkspaceId == workspaceId && row.Id == id && !row.IsDemo),
            models.Observe<CharacterSpecSnapshot>(row => row.WorkspaceId == workspaceId && row.Id == id),
            models.Observe<CombatLogFile>(row => row.WorkspaceId == workspaceId),
            (history, owners, talents, logs) => Read(history.SingleOrDefault(), owners.SingleOrDefault(), talents.SingleOrDefault()?.Snapshot, logs, zone));

    static IEnumerable<PerformanceReading> Read(PerformanceHistory? history, CharacterDetail? owner,
        ExportedSpecSnapshot? spec, IEnumerable<CombatLogFile> logs, TimeZoneInfo zone)
    {
        if (history is null || owner is null) return [];
        var context = new EncounterContext(owner, spec, logs, zone);
        return [new(history.Id, history.WorkspaceId, history.FileModifiedAt, [.. history.Rows.Select(context.For)])];
    }
}

public record PerformancePoint(PerformanceRow Encounter, decimal? DamagePerSecond, decimal? HealingPerSecond,
    PerformanceEquipment? Equipment, PerformanceSpec? Spec, PerformanceUse[] Uses);

public record PerformanceEquipment(DateTimeOffset ObservedAt, double AverageItemLevel, int ObservedSlots);

public record PerformanceSpec(DateTimeOffset ObservedAt, string? Name, SpecTreePoints[] PointsByTree);

public record PerformanceUse(int ItemId, int Count);
