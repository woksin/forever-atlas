using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Progression.Leveling.Preferences;
using ForeverAtlas.Progression.Leveling.StepDeferral;
using ForeverAtlas.Progression.Leveling.StepSkipping;
using ForeverAtlas.Progression.Quests.Journal;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Progression.Leveling.Route;

/// <summary>
/// The leveling decisions of one character. The route itself is not stored; it recomputes from this and observed state.
/// </summary>
[ReadModel]
public record LevelingState(
    CharacterId Id,
    LevelingPreferences? Chosen,
    IEnumerable<string> Skipped,
    IEnumerable<DeferredStep> Deferred)
{
    public static LevelingState? Reduce(WorkspaceItemRemoved removed, LevelingState? current) => null;
    public static LevelingState? Reduce(CharacterRemovedWithWorkspace removed, LevelingState? current) => null;

    public static ISubject<IEnumerable<LevelingState>> LevelingStateForCharacter(CharacterId characterId, IReadModels rm) =>
        rm.Observe<LevelingState>(state => state.Id == characterId);

    public static LevelingState Reduce(LevelingPreferencesSet set, LevelingState? current, EventContext context) =>
        (current ?? Empty(context)) with { Chosen = new(set.Style, set.AvoidPvp, set.Solo, set.Horizon) };

    public static LevelingState Reduce(LevelingStepSkipped skipped, LevelingState? current, EventContext context)
    {
        current ??= Empty(context);
        return current.Skipped.Contains(skipped.StepKey) ? current : current with { Skipped = [.. current.Skipped, skipped.StepKey] };
    }

    public static LevelingState Reduce(LevelingStepDeferred deferred, LevelingState? current, EventContext context)
    {
        current ??= Empty(context);
        return current with
        {
            Deferred = [.. current.Deferred.Where(step => step.StepKey != deferred.StepKey), new DeferredStep(deferred.StepKey, deferred.Until)]
        };
    }

    static LevelingState Empty(EventContext context) => new(new CharacterId(Guid.Parse(context.EventSourceId.Value)), null, [], []);
}

public record LevelingPreferences(LevelingStyle Style, bool AvoidPvp, bool Solo, int Horizon)
{
    public static readonly LevelingPreferences Default = new(LevelingStyle.Fastest, false, false, 7);
}

public record DeferredStep(string StepKey, DateTimeOffset Until);

/// <summary>
/// The next meaningful steps for one character, computed from the quest graph, the preferences and what is known to be done.
/// </summary>
[ReadModel]
public record LevelingRoute(
    CharacterId CharacterId,
    CharacterName Name,
    bool IsDemo,
    int? Level,
    LevelingPreferences Preferences,
    bool PreferencesAreDefault,
    SectionCompleteness QuestCompleteness,
    DateTimeOffset? QuestsObservedAt,
    IEnumerable<LevelingStep> Steps,
    IEnumerable<string> Blocking,
    LevelingRouteCounts Counts,
    IEnumerable<string> NotModeled,
    int CatalogLowestLevel,
    int CatalogHighestLevel,
    CatalogVersion Catalog)
{
    public static async Task<LevelingRoute?> LevelingRouteForCharacter(CharacterId characterId, IReadModels rm, TimeProvider clock)
    {
        var facts = await CharacterFacts.Load(characterId, rm);
        return facts is null ? null : LevelingRouter.Build(facts, clock.GetUtcNow());
    }
}

public record LevelingRouteCounts(
    int Complete,
    int AboveLevel,
    int LockedByPrerequisites,
    int EligibilityUnknown,
    int NotForThisCharacter,
    int FilteredByPreferences,
    int Skipped,
    int Deferred);

public record LevelingStep(
    string Key,
    QuestKey Quest,
    string Name,
    string Zone,
    int MinLevel,
    bool InQuestLog,
    IEnumerable<string> Why,
    IEnumerable<StepPrerequisite> Prerequisites,
    int? Minutes,
    int? Experience,
    long? RewardCopper,
    decimal? ExperiencePerMinute,
    bool Group,
    bool Dungeon,
    bool PvpRisk,
    IEnumerable<StepAlternative> Alternatives,
    Confidence Confidence,
    string ConfidenceReason,
    string CompletionSignal,
    CatalogProvenance Provenance);

public record StepPrerequisite(QuestKey Quest, string Name, QuestEvidence Evidence);

public record StepAlternative(string Key, string Name, string Zone);

public static class LevelingRouter
{
    static readonly string[] _notModeled =
    [
        "Travel time between zones", "Reduced XP for quests far below your level", "Rested XP", "Item rewards and their value",
        "Group availability"
    ];

    public static string StepKeyFor(QuestEntry quest) => $"quest:{quest.Key.Value}";

    public static LevelingRoute Build(CharacterFacts facts, DateTimeOffset now)
    {
        var character = facts.Character;
        var preferences = facts.Route?.Chosen ?? LevelingPreferences.Default;
        var journal = facts.Journal;
        var blocking = new List<string>();
        var counts = new LevelingRouteCounts(0, 0, 0, 0, 0, 0, 0, 0);
        var candidates = new List<QuestEntry>();

        if (character.Level is not { } level)
        {
            blocking.Add("The character's level has not been observed, so no step can be checked for eligibility.");
        }
        else
        {
            foreach (var quest in FixtureCatalog.Quests)
            {
                counts = Classify(quest, facts, preferences, level, now, candidates, counts);
            }
        }

        if (journal is null || journal.Completeness == SectionCompleteness.Unknown)
        {
            blocking.Add("The quest log has not been observed. Only quests you marked manually count as done, and prerequisites cannot be verified.");
        }
        else if (journal.Completeness == SectionCompleteness.Partial)
        {
            blocking.Add("The quest log was only partly observed. A quest that is missing from it may still be done.");
        }

        var attunementPath = AttunementPath();
        var zoneOrder = candidates.GroupBy(quest => quest.Zone).OrderBy(zone => zone.Min(quest => quest.MinLevel)).ThenBy(zone => zone.Key, StringComparer.Ordinal)
            .Select((zone, index) => (zone.Key, index)).ToDictionary(zone => zone.Key, zone => zone.index);
        var ranked = candidates
            .OrderByDescending(quest => journal?.ObservedActive.Contains(quest.Key.Value) == true)
            .ThenBy(quest => StylePriority(quest, preferences.Style, attunementPath, zoneOrder))
            .ThenByDescending(quest => ExperiencePerMinute(quest) ?? -1m)
            .ThenBy(quest => quest.MinLevel)
            .ThenBy(quest => quest.Key.Value)
            .ToArray();
        var chosen = ranked.Take(Math.Clamp(preferences.Horizon, 1, 10)).ToArray();
        var rest = ranked.Skip(chosen.Length).ToArray();

        return new(
            character.Id,
            character.Name,
            character.IsDemo,
            character.Level,
            preferences,
            facts.Route?.Chosen is null,
            journal?.Completeness ?? SectionCompleteness.Unknown,
            journal?.ObservedAt,
            [.. chosen.Select(quest => StepFor(quest, facts, preferences, attunementPath, rest))],
            blocking,
            counts,
            _notModeled,
            FixtureCatalog.Quests.Min(quest => quest.MinLevel),
            FixtureCatalog.Quests.Max(quest => quest.MinLevel),
            FixtureCatalog.Version);
    }

    static LevelingRouteCounts Classify(
        QuestEntry quest, CharacterFacts facts, LevelingPreferences preferences, int level, DateTimeOffset now, List<QuestEntry> candidates, LevelingRouteCounts counts)
    {
        var character = facts.Character;
        var key = StepKeyFor(quest);
        if (QuestStates.CountsAsComplete(QuestStates.EvidenceFor(facts.Journal, quest.Key.Value)))
        {
            return counts with { Complete = counts.Complete + 1 };
        }

        if ((quest.Faction is not null && character.Faction is not null && quest.Faction != character.Faction) ||
            (quest.Class is not null && character.Class is not null && quest.Class != character.Class))
        {
            return counts with { NotForThisCharacter = counts.NotForThisCharacter + 1 };
        }

        if ((quest.Faction is not null && character.Faction is null) || (quest.Class is not null && character.Class is null))
        {
            return counts with { EligibilityUnknown = counts.EligibilityUnknown + 1 };
        }

        if (quest.MinLevel > level)
        {
            return counts with { AboveLevel = counts.AboveLevel + 1 };
        }

        if ((quest.Prerequisites ?? []).Any(prerequisite => !QuestStates.CountsAsComplete(QuestStates.EvidenceFor(facts.Journal, prerequisite.Value))))
        {
            return counts with { LockedByPrerequisites = counts.LockedByPrerequisites + 1 };
        }

        if (facts.Route?.Skipped.Contains(key) == true)
        {
            return counts with { Skipped = counts.Skipped + 1 };
        }

        if (facts.Route?.Deferred.Any(deferred => deferred.StepKey == key && deferred.Until > now) == true)
        {
            return counts with { Deferred = counts.Deferred + 1 };
        }

        if ((preferences.AvoidPvp && quest.PvpRisk) || (preferences.Solo && quest.Group))
        {
            return counts with { FilteredByPreferences = counts.FilteredByPreferences + 1 };
        }

        candidates.Add(quest);
        return counts;
    }

    // Quests that carry an attunement, plus everything they transitively require.
    static HashSet<int> AttunementPath()
    {
        var path = new HashSet<int>();
        var pending = new Stack<QuestEntry>(FixtureCatalog.Quests.Where(quest => quest.Attunement is not null));
        while (pending.TryPop(out var quest))
        {
            if (!path.Add(quest.Key.Value))
            {
                continue;
            }

            foreach (var prerequisite in quest.Prerequisites ?? [])
            {
                if (FixtureCatalog.Quest(prerequisite.Value) is { } required)
                {
                    pending.Push(required);
                }
            }
        }

        return path;
    }

    // Lower sorts first. Preferences order steps; they never invent a numeric weight.
    static int StylePriority(QuestEntry quest, LevelingStyle style, HashSet<int> attunementPath, Dictionary<string, int> zoneOrder) => style switch
    {
        LevelingStyle.DungeonQuestsOnce => quest.Dungeon ? 0 : 1,
        LevelingStyle.Attunements => attunementPath.Contains(quest.Key.Value) ? 0 : 1,
        LevelingStyle.ZoneCompletion => zoneOrder.GetValueOrDefault(quest.Zone, int.MaxValue),
        _ => 0
    };

    static decimal? ExperiencePerMinute(QuestEntry quest) =>
        quest is { Experience: { } experience, Minutes: > 0 and var minutes } ? Math.Round(experience / (decimal)minutes, 1) : null;

    static LevelingStep StepFor(QuestEntry quest, CharacterFacts facts, LevelingPreferences preferences, HashSet<int> attunementPath, QuestEntry[] rest)
    {
        var journal = facts.Journal;
        var inLog = journal?.ObservedActive.Contains(quest.Key.Value) == true;
        var rate = ExperiencePerMinute(quest);
        var unlocks = FixtureCatalog.Quests.Count(other => (other.Prerequisites ?? []).Any(prerequisite => prerequisite == quest.Key));
        var why = new List<string>();
        if (inLog)
        {
            why.Add("Already in your quest log (observed).");
        }

        if (quest.Attunement is not null)
        {
            why.Add($"Part of the attunement '{FixtureCatalog.Attunement(quest.Attunement.Value)?.Name ?? quest.Attunement.Value}'.");
        }
        else if (attunementPath.Contains(quest.Key.Value))
        {
            why.Add("Required on the way to an attunement.");
        }

        if (quest.Dungeon && preferences.Style == LevelingStyle.DungeonQuestsOnce)
        {
            why.Add("Dungeon quest, which your preference puts first.");
        }

        if (preferences.Style == LevelingStyle.ZoneCompletion)
        {
            why.Add($"Continues {quest.Zone}, the lowest zone with open steps.");
        }

        if (unlocks > 0)
        {
            why.Add($"Unlocks {unlocks} further quest(s) in the catalog.");
        }

        why.Add(rate is null
            ? "XP or duration is unknown, so it ranks after steps with known values."
            : FormattableString.Invariant($"About {rate} XP per minute by the catalog's estimate."));

        return new(
            StepKeyFor(quest),
            quest.Key,
            quest.Name,
            quest.Zone,
            quest.MinLevel,
            inLog,
            why,
            [.. (quest.Prerequisites ?? []).Select(prerequisite => new StepPrerequisite(
                prerequisite, FixtureCatalog.Quest(prerequisite.Value)?.Name ?? $"Quest {prerequisite.Value}", QuestStates.EvidenceFor(journal, prerequisite.Value)))],
            quest.Minutes,
            quest.Experience,
            quest.RewardCopper?.Value,
            rate,
            quest.Group,
            quest.Dungeon,
            quest.PvpRisk,
            [.. rest.OrderByDescending(other => other.Zone == quest.Zone).Take(2).Select(other => new StepAlternative(StepKeyFor(other), other.Name, other.Zone))],
            quest.Provenance.IsFixture ? Confidence.Low : rate is null ? Confidence.Low : Confidence.Medium,
            quest.Provenance.IsFixture ? "Fixture catalog row: not a fact about the game." : rate is null ? "XP or duration is missing." : "Catalog estimate without personal measurements.",
            journal is not null && journal.Completeness != SectionCompleteness.Unknown
                ? "Observed when the quest log is imported again, or mark it done manually."
                : "Mark it done manually; the quest log has not been observed.",
            quest.Provenance);
    }
}
