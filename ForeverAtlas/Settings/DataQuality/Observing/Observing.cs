using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.History;
using ForeverAtlas.Agenda.Lockouts.Observing;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Characters.Talents.Observing;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Progression.ForeverMechanics.Observing;
using ForeverAtlas.Progression.Quests.Journal;
using ForeverAtlas.Progression.Reputation.Progress;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Settings.DataQuality.Observing;

/// <summary>
/// Compact evidence for the inbox and its always-visible badge. Joins the same character observations as Data coverage
/// without opening queries for each character in the shell or sending quest logs, inventory and catalog payloads to it.
/// </summary>
[ReadModel]
public record CharacterQualityEvidence(
    CharacterId CharacterId, CharacterName Name, CoverageReading[] Readings, UncataloguedIds ItemIds, UncataloguedIds QuestIds, UncataloguedIds FactionIds)
{
    public static ISubject<IEnumerable<CharacterQualityEvidence>> QualityEvidenceForWorkspace(WorkspaceId workspaceId, IReadModels rm)
    {
        var characters = rm.Observe<CharacterDetail>(character => character.WorkspaceId == workspaceId && !character.IsDemo && character.RetiredAt == null);
        var catalog = rm.Observe<ItemInfo>(item => item.WorkspaceId == workspaceId)
            .Select(items => items.Select(item => item.Observation.ItemId).ToHashSet());

        var batches = ImportBatch.ImportHistory(workspaceId, rm).Select(rows => rows.ToDictionary(batch => batch.Id));

        return characters.Publish(roster => Observable.CombineLatest(
            roster,
            roster.Select(rows => rows.Select(character => character.Id).OrderBy(id => id.Value).ToArray())
                .DistinctUntilChanged(ids => string.Join(",", ids.Select(id => id.Value)))
                .Select(ids => ObserveSections(ids, rm)).Switch(),
            catalog, batches, Compose)).AsLiveQuery();
    }

    static IObservable<RelatedSections> ObserveSections(CharacterId[] ids, IReadModels rm) => ids.Length == 0
        ? Observable.Return(new RelatedSections([], [], [], [], [], []))
        : Observable.CombineLatest(
            rm.Observe<CharacterObservedLockouts>(row => ids.Contains(row.Id)),
            rm.Observe<QuestJournal>(row => ids.Contains(row.Id)),
            rm.Observe<CharacterTalents>(row => ids.Contains(row.Id)),
            rm.Observe<ReputationState>(row => ids.Contains(row.Id)),
            rm.Observe<CharacterForeverProgression>(row => ids.Contains(row.Id)),
            (lockouts, quests, talents, reputation, mechanics) => new RelatedSections(ids, lockouts, quests, talents, reputation, mechanics));

    static IEnumerable<CharacterQualityEvidence> Compose(
        IEnumerable<CharacterDetail> roster, RelatedSections related, HashSet<int> catalog,
        IReadOnlyDictionary<ImportBatchId, ImportBatch> batches)
    {
        var lockouts = related.Lockouts.ToDictionary(row => row.Id);
        var journals = related.Quests.ToDictionary(row => row.Id);
        var talents = related.Talents.ToDictionary(row => row.Id);
        var reputations = related.Reputation.ToDictionary(row => row.Id);
        var mechanics = related.Mechanics.ToDictionary(row => row.Id);
        // Archived and linked-away characters are not captured under this identity, so they have no gaps to close.
        return roster.Where(character => related.CharacterIds.Contains(character.Id) && character.ArchivedAt is null && character.LinkedInto is null)
            .OrderBy(character => character.Name.Value, StringComparer.Ordinal)
            .Select(character =>
            {
                var quests = journals.GetValueOrDefault(character.Id);
                var reputation = reputations.GetValueOrDefault(character.Id);
                return new CharacterQualityEvidence(character.Id, character.Name,
                    Coverage(character, lockouts.GetValueOrDefault(character.Id), quests, talents.GetValueOrDefault(character.Id),
                        reputation, mechanics.GetValueOrDefault(character.Id)?.Evidence)
                        .Select(reading => reading with { AddonVersion = CaptureHints.AddonVersionFor(character, reading.ObservedAt, batches) }).ToArray(),
                    Summarize(ObservedItems(character).Where(id => !catalog.Contains(id))),
                    Summarize(UncataloguedQuests(quests)),
                    Summarize(UncataloguedFactions(reputation)));
            }).ToArray();
    }

    static CoverageReading[] Coverage(CharacterDetail character, CharacterObservedLockouts? lockouts, QuestJournal? quests,
        CharacterTalents? talents, ReputationState? reputation, ExportedForeverProgression? mechanics) =>
        [
            new("bags", character.Bags?.Completeness, character.Bags?.ObservedAt),
            new("bank", character.Bank?.Completeness, character.Bank?.ObservedAt),
            new("mail", character.Mail?.Completeness, character.Mail?.ObservedAt),
            new("auctions", character.Auctions?.Completeness, character.Auctions?.ObservedAt),
            new("equipment", character.Equipment?.Completeness, character.Equipment?.ObservedAt),
            new("repairQuote", character.RepairQuote is null ? null : SectionCompleteness.Complete, character.RepairQuote?.ObservedAt),
            new("professions", character.Professions?.Completeness, character.Professions?.ObservedAt),
            new("lockouts", lockouts?.Completeness, lockouts?.ObservedAt),
            new("quests", quests?.Completeness, quests?.ActiveObservedAt),
            new("questHistory", quests?.Completeness, quests?.CompletedObservedAt),
            new("talents", talents?.Completeness, talents?.ObservedAt),
            new("reputation", reputation?.Completeness, reputation?.ObservedAt),
            new("currency", character.Currency?.Completeness, character.Currency?.ObservedAt),
            new("clientBuild", character.ClientBuild?.Completeness, character.ClientBuild?.ObservedAt),
            new("mounts", character.Mounts?.Completeness, character.Mounts?.ObservedAt),
            new("legacyPoints", SectionCompleteness.Partial, mechanics?.LegacyPoints?.ObservedAt),
            new("wellRested", SectionCompleteness.Partial, mechanics?.WellRested?.ObservedAt),
            new("legacyChallenges", SectionCompleteness.Partial, mechanics?.Challenges?.ObservedAt),
            new("libraryBooks", SectionCompleteness.Partial, mechanics?.LibraryBooks?.ObservedAt),
        ];

    static IEnumerable<int> ObservedItems(CharacterDetail character) =>
        (character.Bags?.Items ?? []).Concat(character.Bank?.Items ?? []).Concat(character.Mail?.Items ?? []).Select(item => item.ItemId)
            .Concat(character.Equipment?.Slots.Select(slot => slot.ItemId) ?? [])
            .Concat(character.Auctions?.Listings?.Select(listing => listing.ItemId) ?? [])
            .Where(id => id > 0);

    static IEnumerable<int> UncataloguedQuests(QuestJournal? quests) =>
        (quests?.ObservedActive ?? []).Concat(quests?.ObservedCompleted ?? [])
            .Where(id => id > 0 && FixtureCatalog.Quest(id) is null);

    static IEnumerable<int> UncataloguedFactions(ReputationState? reputation) =>
        (reputation?.Factions.Select(faction => faction.FactionId) ?? [])
            .Concat(reputation?.Standings?.Where(row => row.IsHeader is not true).Select(row => row.FactionId).OfType<int>() ?? [])
            .Where(id => id > 0 && FixtureCatalog.Faction(id) is null);

    static UncataloguedIds Summarize(IEnumerable<int> ids)
    {
        const int sampleLimit = 20;
        var ordered = ids.Distinct().Order().ToArray();
        return new(ordered.Length, [.. ordered.Take(sampleLimit)]);
    }

    record RelatedSections(CharacterId[] CharacterIds, IEnumerable<CharacterObservedLockouts> Lockouts, IEnumerable<QuestJournal> Quests,
        IEnumerable<CharacterTalents> Talents, IEnumerable<ReputationState> Reputation, IEnumerable<CharacterForeverProgression> Mechanics);
}

public record CoverageReading(string Section, SectionCompleteness? Completeness, DateTimeOffset? ObservedAt, string? AddonVersion = null);

public record UncataloguedIds(int Count, int[] Sample);
