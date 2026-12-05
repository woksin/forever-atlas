using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Progression.Quests.ManualCompletion;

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
    IEnumerable<ManualQuestCompletion> Manual)
{
    public static ISubject<IEnumerable<QuestJournal>> QuestJournalForCharacter(CharacterId characterId, IReadModels rm) =>
        rm.Observe<QuestJournal>(journal => journal.Id == characterId);

    public static QuestJournal Reduce(QuestStateObserved observed, QuestJournal? current, EventContext context)
    {
        current ??= Empty(context);
        return SectionMerge.ShouldReplace(current.Completeness, current.ObservedAt, observed.Completeness, observed.ObservedAt)
            ? current with
            {
                Completeness = observed.Completeness,
                ObservedAt = observed.ObservedAt,
                ObservedCompleted = observed.Completeness == SectionCompleteness.Unknown ? [] : observed.CompletedQuestIds,
                ObservedActive = observed.Completeness == SectionCompleteness.Unknown ? [] : observed.ActiveQuestIds
            }
            : current;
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
