using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Farming.Places;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Progression.Quests.Journal;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Progression.Quests.Overlap;

/// <summary>
/// What one character's quest log says about a quest that two or more characters carry.
/// </summary>
public enum AltQuestState
{
    /// <summary>The quest is in the active log.</summary>
    InProgress,

    /// <summary>The quest is in the observed completed list.</summary>
    CompletedInLog,

    /// <summary>The log was read in full or in part and does not list the quest.</summary>
    NotInLog,

    /// <summary>No quest log was observed for this character, so nothing is known.</summary>
    NotObserved
}

/// <summary>
/// One character's state for an overlapping quest, with the level and the age of the reading it comes from.
/// </summary>
public record AltQuestStatus(CharacterId Character, CharacterName Name, int? Level, AltQuestState State, DateTimeOffset? ReadAt);

/// <summary>
/// A quest id found in the active logs of two or more of the player's own characters in a workspace.
/// Names are only those the client reported; the zone comes from the catalog entry when one exists and is otherwise unknown.
/// </summary>
[ReadModel]
public record AltQuestOverlap(string Id, QuestKey QuestId, string? Name, PlaceZone? Zone, IEnumerable<AltQuestStatus> Characters)
{
    public static ISubject<IEnumerable<AltQuestOverlap>> AltQuestOverlapInWorkspace(WorkspaceId workspaceId, IReadModels rm) =>
        Observable.CombineLatest(
            rm.Observe<CharacterDirectoryEntry>(row => row.WorkspaceId == workspaceId && row.RetiredAt == null && row.ArchivedAt == null && !row.IsLinkedAlias),
            rm.Observe<QuestJournal>(),
            Rows).AsLiveQuery();

    static IEnumerable<AltQuestOverlap> Rows(IEnumerable<CharacterDirectoryEntry> characters, IEnumerable<QuestJournal> journals)
    {
        var byId = journals.ToDictionary(journal => journal.Id);
        var own = characters.OrderBy(row => row.Name.Value, StringComparer.OrdinalIgnoreCase).ThenBy(row => row.Id.Value).ToArray();
        var carried = own
            .SelectMany(row => byId.TryGetValue(row.Id, out var journal) && journal.Completeness != SectionCompleteness.Unknown
                ? journal.ObservedActive.Distinct().Select(quest => quest)
                : [])
            .GroupBy(quest => quest)
            .Where(group => group.Count() >= 2)
            .Select(group => group.Key);

        return carried.Select(quest =>
        {
            var name = own.Select(row => byId.GetValueOrDefault(row.Id))
                .SelectMany(journal => journal?.ActiveNames ?? [])
                .FirstOrDefault(reported => reported.QuestId == quest && !string.IsNullOrWhiteSpace(reported.Name))?.Name;
            var zone = FixtureCatalog.Quest(quest)?.Zone;
            return new AltQuestOverlap(quest.ToString(), quest, name, zone is null ? null : new PlaceZone(zone),
                own.Select(row => Status(row, byId.GetValueOrDefault(row.Id), quest)).ToArray());
        })
        .OrderBy(overlap => overlap.Zone is null).ThenBy(overlap => overlap.Zone?.Value, StringComparer.OrdinalIgnoreCase).ThenBy(overlap => overlap.QuestId.Value)
        .ToArray();
    }

    static AltQuestStatus Status(CharacterDirectoryEntry row, QuestJournal? journal, int quest)
    {
        var readAt = journal?.ActiveObservedAt ?? journal?.ObservedAt;
        var state = journal is null || journal.Completeness == SectionCompleteness.Unknown ? AltQuestState.NotObserved
            : journal.ObservedActive.Contains(quest) ? AltQuestState.InProgress
            : journal.ObservedCompleted.Contains(quest) ? AltQuestState.CompletedInLog
            : AltQuestState.NotInLog;
        return new(row.Id, row.Name, row.Level, state, state == AltQuestState.NotObserved ? null : readAt);
    }
}
