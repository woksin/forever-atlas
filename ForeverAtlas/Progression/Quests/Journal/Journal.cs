using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Progression.Quests.ManualCompletion;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Progression.Quests.Journal;

/// <summary>
/// Observed quest state and manual completions of one character, kept apart.
/// </summary>
[ReadModel]
public record QuestJournal(
    CharacterId Id,
    SectionCompleteness Completeness,
    DateTimeOffset? ObservedAt,
    IEnumerable<int> ObservedCompleted,
    IEnumerable<int> ObservedActive,
    IEnumerable<ManualQuestCompletion> Manual,
    string? Source = null,
    ObservedQuestName[]? ActiveNames = null,
    DateTimeOffset? ActiveObservedAt = null,
    DateTimeOffset? CompletedObservedAt = null,
    string? ActiveSource = null,
    string? CompletedSource = null)
{
    public static ISubject<IEnumerable<QuestJournal>> QuestJournalForCharacter(CharacterId characterId, IReadModels rm) =>
        LinkedObservations.ObserveFor(characterId, rm, ids => rm.Observe<QuestJournal>(row => ids.Contains(row.Id)), row => row.Id,
            rows => Combine(characterId, rows)).AsLiveQuery();

    static QuestJournal? Combine(CharacterId id, QuestJournal[] rows)
    {
        if (LinkedObservations.Latest(rows, row => row.ObservedAt) is not { } latest) return null;
        var active = LinkedObservations.Latest(rows, row => row.ActiveObservedAt) ?? latest;
        var completed = LinkedObservations.Latest(rows, row => row.CompletedObservedAt) ?? latest;
        return latest with
        {
            Id = id,
            ObservedActive = active.ObservedActive,
            ActiveObservedAt = active.ActiveObservedAt,
            ActiveNames = active.ActiveNames,
            ActiveSource = active.ActiveSource,
            ObservedCompleted = completed.ObservedCompleted,
            CompletedObservedAt = completed.CompletedObservedAt,
            CompletedSource = completed.CompletedSource,
            Manual = rows.FirstOrDefault(row => row.Id == id)?.Manual ?? []
        };
    }

    public static QuestJournal? Reduce(WorkspaceItemRemoved removed, QuestJournal? current) => null;
    public static QuestJournal? Reduce(CharacterRemovedWithWorkspace removed, QuestJournal? current) => null;

    public static QuestJournal Reduce(QuestStateObserved observed, QuestJournal? current, EventContext context)
    {
        current ??= Empty(context);
        if (observed.ActiveObservedAt is null && observed.CompletedObservedAt is null)
        {
            return ApplyCombinedObservation(current, observed);
        }

        if (observed.Completeness == SectionCompleteness.Unknown) return current;

        var merged = current;
        if (observed.ActiveObservedAt is { } activeAt && CanRefresh(current, current.ActiveObservedAt, observed.Completeness, activeAt))
        {
            merged = merged with
            {
                ObservedActive = observed.ActiveQuestIds, ActiveNames = observed.ActiveNames,
                ActiveObservedAt = activeAt, ActiveSource = observed.Source
            };
        }
        if (observed.CompletedObservedAt is { } completedAt && CanRefresh(current, current.CompletedObservedAt, observed.Completeness, completedAt))
        {
            merged = merged with
            {
                ObservedCompleted = observed.CompletedQuestIds, CompletedObservedAt = completedAt, CompletedSource = observed.Source
            };
        }
        return SectionMerge.ShouldReplace(current.Completeness, current.ObservedAt, observed.Completeness, observed.ObservedAt)
            ? merged with { Completeness = observed.Completeness, ObservedAt = observed.ObservedAt, Source = observed.Source }
            : merged;
    }

    static bool CanRefresh(QuestJournal current, DateTimeOffset? currentTime,
        SectionCompleteness completeness, DateTimeOffset observedAt) =>
        SectionMerge.ShouldReplace(current.Completeness, currentTime, completeness, observedAt);

    static QuestJournal ApplyCombinedObservation(QuestJournal current, QuestStateObserved observed)
    {
        if (!SectionMerge.ShouldReplace(current.Completeness, current.ObservedAt, observed.Completeness, observed.ObservedAt)) return current;

        var known = observed.Completeness != SectionCompleteness.Unknown;
        return current with
        {
            Completeness = observed.Completeness,
            ObservedAt = observed.ObservedAt,
            Source = observed.Source,
            ObservedCompleted = known ? observed.CompletedQuestIds : [],
            ObservedActive = known ? observed.ActiveQuestIds : [],
            ActiveNames = known ? observed.ActiveNames : null,
            ActiveObservedAt = null, CompletedObservedAt = null,
            ActiveSource = observed.Source, CompletedSource = observed.Source
        };
    }

    public static QuestJournal Reduce(QuestMarkedCompleteManually marked, QuestJournal? current, EventContext context)
    {
        current ??= Empty(context);
        return current.Manual.Any(manual => manual.Quest == marked.Quest)
            ? current
            : current with { Manual = [.. current.Manual, new ManualQuestCompletion(marked.Quest, marked.MarkedAt)] };
    }

    static QuestJournal Empty(EventContext context) =>
        new(new CharacterId(Guid.Parse(context.EventSourceId.Value)), SectionCompleteness.Unknown, null, [], [], []);
}

public record ManualQuestCompletion(QuestKey Quest, DateTimeOffset MarkedAt);

/// <summary>
/// The quest log as the screens show it: catalog quests joined with observed and manual state, each with its provenance.
/// </summary>
[ReadModel]
public record QuestLog(
    CharacterId CharacterId,
    SectionCompleteness Completeness,
    DateTimeOffset? ObservedAt,
    IEnumerable<QuestLogEntry> Entries,
    int ObservedCompletedOutsideCatalog,
    int Conflicts,
    CatalogVersion Catalog)
{
    public static async Task<QuestLog> QuestLogForCharacter(CharacterId characterId, IReadModels rm)
    {
        var journal = await rm.GetInstanceById<QuestJournal>(characterId.Value);
        var known = FixtureCatalog.Quests.Select(quest => quest.Key.Value).ToHashSet();
        var outside = (journal?.ObservedActive ?? []).Concat(journal?.Manual.Select(manual => manual.Quest.Value) ?? [])
            .Where(quest => !known.Contains(quest)).Distinct().Order();
        var entries = FixtureCatalog.Quests
            .Select(quest => QuestLogEntries.For(journal, quest.Key.Value, quest))
            .Concat(outside.Select(quest => QuestLogEntries.For(journal, quest, null)))
            .ToArray();
        return new(
            characterId,
            journal?.Completeness ?? SectionCompleteness.Unknown,
            journal?.ObservedAt,
            entries,
            journal?.ObservedCompleted.Count(quest => !known.Contains(quest)) ?? 0,
            entries.Count(entry => entry.Conflict),
            FixtureCatalog.Version);
    }
}

public record QuestLogEntry(
    QuestKey Quest,
    string Name,
    string? Zone,
    int? MinLevel,
    QuestEvidence Evidence,
    bool CountsAsComplete,
    bool ManuallyMarked,
    DateTimeOffset? MarkedAt,
    bool Conflict,
    bool InCatalog,
    CatalogProvenance? Provenance);

static class QuestLogEntries
{
    internal static QuestLogEntry For(QuestJournal? journal, int quest, QuestEntry? entry)
    {
        var evidence = QuestStates.EvidenceFor(journal, quest);
        return new(
            quest,
            entry?.Name ?? $"Quest {quest} (not in catalog)",
            entry?.Zone,
            entry?.MinLevel,
            evidence,
            QuestStates.CountsAsComplete(evidence),
            QuestStates.IsMarkedManually(journal, quest),
            journal?.Manual.FirstOrDefault(manual => manual.Quest.Value == quest)?.MarkedAt,
            QuestStates.IsConflict(journal, quest),
            entry is not null,
            entry?.Provenance);
    }
}

public static class QuestStates
{
    /// <summary>
    /// Evidence for one quest. Only a complete observed section can say that a quest is not done.
    /// </summary>
    public static QuestEvidence EvidenceFor(QuestJournal? journal, int quest)
    {
        if (journal is null)
        {
            return QuestEvidence.Unknown;
        }

        if (journal.Completeness != SectionCompleteness.Unknown)
        {
            if (journal.ObservedCompleted.Contains(quest))
            {
                return QuestEvidence.ObservedComplete;
            }

            if (journal.ObservedActive.Contains(quest))
            {
                return QuestEvidence.ObservedActive;
            }

            if (journal.Completeness == SectionCompleteness.Complete)
            {
                return QuestEvidence.ObservedNotComplete;
            }
        }

        return IsMarkedManually(journal, quest) ? QuestEvidence.ManualComplete : QuestEvidence.Unknown;
    }

    public static bool IsMarkedManually(QuestJournal? journal, int quest) =>
        journal?.Manual.Any(manual => manual.Quest.Value == quest) == true;

    public static bool CountsAsComplete(QuestEvidence evidence) => evidence is QuestEvidence.ObservedComplete or QuestEvidence.ManualComplete;

    /// <summary>
    /// A manual mark that an observation contradicts.
    /// </summary>
    public static bool IsConflict(QuestJournal? journal, int quest) =>
        IsMarkedManually(journal, quest) && EvidenceFor(journal, quest) is QuestEvidence.ObservedActive or QuestEvidence.ObservedNotComplete;
}
