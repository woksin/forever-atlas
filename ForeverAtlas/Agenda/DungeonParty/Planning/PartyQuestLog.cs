using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Progression.Quests.ItemNeeds;
using ForeverAtlas.Progression.Quests.Journal;

namespace ForeverAtlas.Agenda.DungeonParty.Planning;

sealed record PartyQuestLog(PartyQuestContext Context, QuestJournal? Journal, DateTimeOffset? ActiveAt, int[] QuestIds)
{
    internal static PartyQuestLog For(PartySelection group, IEnumerable<QuestJournal> journals, DateTimeOffset now)
    {
        var owner = group.Character;
        var context = new PartyQuestContext(owner.Region, owner.Ruleset, owner.IsDemo);
        var known = journals.Where(row => row.Completeness != SectionCompleteness.Unknown &&
            (row.ActiveSource is not null || row.ActiveObservedAt is not null || row.ObservedActive.Any()) &&
            !(ActiveReadingAt(row) > now));
        var log = LinkedObservations.Latest(known, ActiveReadingAt);
        if (log is null) return new(context, null, null, []);
        var at = ActiveReadingAt(log);
        var completedAt = log.CompletedObservedAt;
        HashSet<int> completed = completedAt <= now && completedAt > at ? log.ObservedCompleted.ToHashSet() : [];
        return new(context, log, at, [.. log.ObservedActive.Distinct().Where(id => !completed.Contains(id)).Order()]);
    }

    // A later completed-only read may have replaced the section timestamp of a legacy combined log.
    static DateTimeOffset? ActiveReadingAt(QuestJournal journal) =>
        journal.ActiveObservedAt ?? (journal.CompletedObservedAt is null ? journal.ObservedAt : null);

    internal PartyQuests SharedWith(HashSet<(PartyQuestContext, int)> shared, ExportedQuestItemNeeds? objectives, DateTimeOffset now)
    {
        var names = (Journal?.ActiveNames ?? []).ToLookup(row => row.QuestId);
        var readings = objectives is not null && objectives.ObservedAt <= now ? objectives : null;
        var objectivesByQuest = (readings?.Rows ?? []).Where(row => row.Finished != true && !string.IsNullOrWhiteSpace(row.Text))
            .ToLookup(row => row.QuestId);
        var quests = QuestIds.Where(id => shared.Contains((Context, id))).Select(id => new PartyQuest(id,
            names[id].FirstOrDefault(row => !string.IsNullOrWhiteSpace(row.Name))?.Name ?? objectivesByQuest[id].FirstOrDefault()?.QuestTitle,
            [.. objectivesByQuest[id].Select(row => new PartyQuestObjective(row.Text, readings!.ObservedAt))]));
        return new([.. quests], ActiveAt, Journal?.Completeness ?? SectionCompleteness.Unknown);
    }
}

readonly record struct PartyQuestContext(GameRegion Region, GameRuleset Ruleset, bool IsDemo);
