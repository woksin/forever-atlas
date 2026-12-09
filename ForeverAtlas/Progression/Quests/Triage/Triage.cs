using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Exporting;
using ForeverAtlas.Progression.Quests.ItemNeeds;
using ForeverAtlas.Progression.Quests.Journal;
using ForeverAtlas.Progression.Quests.Watching;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Progression.Quests.Triage;

public record QuestObjectiveWindow(int QuestId, QuestItemObjective[] Objectives, DateTimeOffset Since);

/// <summary>The latest B-483 reading and the beginning of each unchanged objective set on that stream.</summary>
[ReadModel]
public record QuestObjectiveHistory(CharacterId Id, DateTimeOffset ObservedAt, QuestObjectiveWindow[] Windows)
{
    public static QuestObjectiveHistory Reduce(QuestItemNeedsObserved observed, QuestObjectiveHistory? current, EventContext context)
    {
        var evidence = observed.Evidence;
        var samples = evidence.Rows.GroupBy(row => row.QuestId)
            .ToDictionary(group => group.Key, group => group.OrderBy(row => row.Objective).ToArray());
        return current is not null && evidence.ObservedAt <= current.ObservedAt
            ? current.BreakContradictedWindows(evidence.ObservedAt, samples)
            : new(new CharacterId(Guid.Parse(context.EventSourceId.Value)), evidence.ObservedAt,
                [.. NewWindows(evidence.ObservedAt, samples, current?.Windows ?? [])]);
    }

    public static QuestObjectiveHistory? Reduce(WorkspaceItemRemoved removed, QuestObjectiveHistory? current) => null;
    public static QuestObjectiveHistory? Reduce(CharacterRemovedWithWorkspace removed, QuestObjectiveHistory? current) => null;

    static IEnumerable<QuestObjectiveWindow> NewWindows(DateTimeOffset at, Dictionary<int, QuestItemObjective[]> samples, QuestObjectiveWindow[] windows)
    {
        var prior = windows.ToDictionary(window => window.QuestId);
        foreach (var (questId, objectives) in samples)
        {
            var since = prior.TryGetValue(questId, out var window) && window.Objectives.SequenceEqual(objectives) ? window.Since : at;
            yield return new(questId, objectives, since);
        }
    }

    // A late conflicting reading can disprove a streak but cannot replace or backdate the latest evidence.
    QuestObjectiveHistory BreakContradictedWindows(DateTimeOffset at, Dictionary<int, QuestItemObjective[]> samples) => this with
    {
        Windows = [.. Windows.Select(window => at >= window.Since &&
            (!samples.TryGetValue(window.QuestId, out var rows) || !window.Objectives.SequenceEqual(rows))
                ? window with { Since = ObservedAt } : window)]
    };
}

public record QuestTriageEntry(int QuestId, string? Title, DateTimeOffset? ObjectivesSince, bool? Ready, DateTimeOffset? ReadyObservedAt);

[ReadModel]
public record CharacterQuestTriage(CharacterId Id, DateTimeOffset? ActiveObservedAt, DateTimeOffset? ObjectivesObservedAt, QuestTriageEntry[] Entries)
{
    [NotAnExport("Reads quest observations for an active character in the selected workspace.")]
    public static ISubject<IEnumerable<CharacterQuestTriage>> QuestTriageForCharacter(
        WorkspaceId workspaceId, CharacterId characterId, IReadModels models, TimeProvider clock) =>
        models.Observe<WorkspaceContents>(row => row.Id == workspaceId && !row.IsDeleted)
            .CombineLatest(models.Observe<CharacterDetail>(row => row.WorkspaceId == workspaceId && (row.Id == characterId || row.LinkedInto == characterId)),
                (workspaces, rows) => ActiveMembers(characterId, workspaces.FirstOrDefault(), rows))
            .DistinctUntilChanged(ids => string.Join(",", ids.Select(id => id.Value)))
            .Select(ids => ids.Length == 0 ? Observable.Return<IEnumerable<CharacterQuestTriage>>([])
                : ObserveMembers((workspaceId, characterId), ids, models, clock))
            .Switch().AsLiveQuery();

    static CharacterId[] ActiveMembers(CharacterId id, WorkspaceContents? workspace, IEnumerable<CharacterDetail> rows)
    {
        if (workspace is null) return [];
        var eligible = rows.Where(row => row.IsDemo == workspace.IsDemo).ToArray();
        return eligible.Any(row => row.Id == id && row.RetiredAt is null && row.LinkedInto is null)
            ? LinkedObservations.Members(id, eligible) : [];
    }

    static IObservable<IEnumerable<CharacterQuestTriage>> ObserveMembers(
        (WorkspaceId Workspace, CharacterId Character) scope, CharacterId[] members, IReadModels models, TimeProvider clock)
    {
        var workspace = scope.Workspace;
        return Observable.CombineLatest(
            models.Observe<QuestJournal>(row => members.Contains(row.Id)),
            models.Observe<QuestObjectiveHistory>(row => members.Contains(row.Id)),
            models.Observe<CharacterWatchedQuests>(row => row.WorkspaceId == workspace && members.Contains(row.Id)),
            (logs, histories, watches) => (IEnumerable<CharacterQuestTriage>)[View((scope.Character, clock.GetUtcNow()), logs, histories, watches)]);
    }

    static CharacterQuestTriage View((CharacterId Id, DateTimeOffset Now) scope, IEnumerable<QuestJournal> logs,
        IEnumerable<QuestObjectiveHistory> histories, IEnumerable<CharacterWatchedQuests> watches)
    {
        var (id, now) = scope;
        var active = LatestActiveLog(id, logs, now);
        var history = histories.Where(row => row.ObservedAt <= now && (active.Log is null || row.Id == active.Log.Id))
            .OrderByDescending(row => row.ObservedAt).ThenBy(row => row.Id != id).ThenBy(row => row.Id.Value).FirstOrDefault();
        var watched = watches.FirstOrDefault(row => row.Id == (active.Log?.Id ?? history?.Id));
        var readings = ReadyReadings(watched, active.At ?? history?.ObservedAt, now);
        return new(id, active.At, history?.ObservedAt, BuildEntries(active.Log, history, readings));
    }

    static (QuestJournal? Log, DateTimeOffset? At) LatestActiveLog(CharacterId id, IEnumerable<QuestJournal> logs, DateTimeOffset now) =>
        logs.Select(log => (Log: log, At: ActiveAt(log)))
            .Where(candidate => candidate.At <= now).OrderByDescending(candidate => candidate.At)
            .ThenBy(candidate => candidate.Log.Id != id).ThenBy(candidate => candidate.Log.Id.Value).FirstOrDefault();

    static DateTimeOffset? ActiveAt(QuestJournal log) => log.Completeness == SectionCompleteness.Unknown ? null :
        log.ActiveObservedAt ?? (log.CompletedObservedAt is null && log.ObservedActive.Any() ? log.ObservedAt : null);

    static Dictionary<int, WatchedQuestReading> ReadyReadings(CharacterWatchedQuests? watched, DateTimeOffset? observedAt, DateTimeOffset now) =>
        (watched?.Evidence.Rows ?? []).Where(row => row.InLog == true && row.Ready.HasValue && row.At >= observedAt && row.At <= now)
            .ToDictionary(row => row.QuestId);

    static QuestTriageEntry[] BuildEntries(QuestJournal? log, QuestObjectiveHistory? history, Dictionary<int, WatchedQuestReading> readings)
    {
        var objectives = (history?.Windows ?? []).ToDictionary(window => window.QuestId);
        var names = (log?.ActiveNames ?? []).Where(row => !string.IsNullOrWhiteSpace(row.Name))
            .DistinctBy(row => row.QuestId).ToDictionary(row => row.QuestId, row => row.Name);
        var ids = log?.ObservedActive ?? objectives.Keys;
        return [.. ids.Where(quest => quest > 0).Distinct().Select(quest => Entry(quest, names.GetValueOrDefault(quest),
            objectives.GetValueOrDefault(quest), readings.GetValueOrDefault(quest)))];
    }

    static QuestTriageEntry Entry(int quest, string? activeName, QuestObjectiveWindow? objectives, WatchedQuestReading? watched) =>
        new(quest, activeName ?? objectives?.Objectives[0].QuestTitle ?? watched?.Name, objectives?.Since, watched?.Ready, watched?.At);
}
