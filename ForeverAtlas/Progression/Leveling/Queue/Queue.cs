using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Journey.Timeline;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Progression.Leveling.Eta;
using ForeverAtlas.Progression.Leveling.Ordering;
using ForeverAtlas.Progression.Leveling.PlayedTime;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Progression.Leveling.Queue;

/// <summary>The player's explicit order, without any observed or derived data.</summary>
[ReadModel]
public record LevelingQueueOrder(WorkspaceId Id, CharacterId[] CharacterIds)
{
    public static LevelingQueueOrder Reduce(LevelingQueueOrderSet order, LevelingQueueOrder? current, EventContext context) =>
        new(new WorkspaceId(Guid.Parse(context.EventSourceId.Value)), order.CharacterIds);

    public static LevelingQueueOrder? Reduce(WorkspaceDeleted deleted, LevelingQueueOrder? current) => null;
}

/// <summary>A queued character with dated level and /played evidence. Ranges use the same pace as the character ETA.</summary>
[ReadModel]
public record LevelingQueueEntry(CharacterId CharacterId, CharacterName Name, LevelingEta Eta,
    DateTimeOffset? LevelObservedAt, long? TotalPlayedSeconds, DateTimeOffset? PlayedObservedAt)
{
    public int? TargetLevel => Eta.Level is { } level ? Eta.LevelCap ?? level + 1 : null;

    public LevelPace? PlayedEstimate => LevelsRemaining is { } levels ? Eta.PlayedTime.ForLevels(levels) : null;

    public LevelPace? CalendarEstimate => LevelsRemaining is { } levels ? Eta.CalendarTime.ForLevels(levels) : null;

    int? LevelsRemaining => Eta.Level is { } level && TargetLevel > level ? TargetLevel - level : null;

    public static ISubject<IEnumerable<LevelingQueueEntry>> LevelingQueueInWorkspace(WorkspaceId workspaceId, IReadModels models) =>
        models.Observe<LevelingQueueOrder>(order => order.Id == workspaceId)
            .Select(orders => ObserveEntries(workspaceId, orders.FirstOrDefault()?.CharacterIds ?? [], models))
            .Switch()
            .AsLiveQuery();

    static IObservable<IEnumerable<LevelingQueueEntry>> ObserveEntries(WorkspaceId workspaceId, CharacterId[] ids, IReadModels models) =>
        ids.Length == 0 ? Observable.Return<IEnumerable<LevelingQueueEntry>>([]) : Observable.CombineLatest(
            models.Observe<CharacterDirectoryEntry>(row => row.WorkspaceId == workspaceId && row.RetiredAt == null && ids.Contains(row.Id)),
            models.Observe<CharacterPlayedTime>(row => row.WorkspaceId == workspaceId && ids.Contains(row.Id)),
            models.Observe<CharacterJourney>(row => ids.Contains(row.Id)),
            (characters, played, journeys) => Compose(ids, characters, played, journeys));

    static IEnumerable<LevelingQueueEntry> Compose(CharacterId[] ids, IEnumerable<CharacterDirectoryEntry> characters,
        IEnumerable<CharacterPlayedTime> played, IEnumerable<CharacterJourney> journeys)
    {
        var byId = characters.ToDictionary(character => character.Id);
        var playedById = played.ToDictionary(row => row.Id);
        var journeysById = journeys.ToDictionary(row => row.Id);
        return [.. ids.Where(byId.ContainsKey).Select(id => Entry(byId[id], playedById.GetValueOrDefault(id), journeysById.GetValueOrDefault(id)))];
    }

    static LevelingQueueEntry Entry(CharacterDirectoryEntry character, CharacterPlayedTime? played, CharacterJourney? journey)
    {
        var (eta, levelObservedAt) = LevelingEta.Evaluate(character, played, journey);
        var latest = played?.Snapshots.LastOrDefault(PlayedTimeRules.IsPlayedObservation);
        return new(character.Id, character.Name, eta, levelObservedAt, latest?.TotalPlayedSeconds, latest?.At);
    }
}
