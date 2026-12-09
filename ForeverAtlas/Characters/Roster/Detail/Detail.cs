using ForeverAtlas.Characters.WeaponSkills.Tracking;
using ForeverAtlas.Characters.WeaponSkills.Observing;
using ForeverAtlas.Agenda.Repeatables.Observing;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Progression.Quests.RewardChoices;
using ForeverAtlas.Farming.Gathering.Observing;
using ForeverAtlas.Progression.Quests.ItemNeeds;
using ForeverAtlas.Workshop.Enchanting.Yields;
using ForeverAtlas.Characters.Pets.Roster;
using ForeverAtlas.Progression.Sightings.Observing;
using ForeverAtlas.Progression.Instances.Recaps;
using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Identity;
using ForeverAtlas.Characters.Roster.Roles;
using ForeverAtlas.Goals.Gold.Reserving;
using ForeverAtlas.Onboarding.Setup.Mapping;
using ForeverAtlas.Professions.Matrix.SkillLines;
using ForeverAtlas.Workspaces.Workspace.Deletion;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Characters.Roster.Detail;

[ReadModel]
public record CharacterDetail(
    CharacterId Id,
    WorkspaceId WorkspaceId,
    CharacterName Name,
    string? Class,
    string? Race,
    int? Level,
    string? Faction,
    GameRegion Region,
    GameRuleset Ruleset,
    DateTimeOffset LastObservedAt,
    bool IsDemo,
    IEnumerable<ImportBatchId> Batches,
    InventorySection? Bags = null,
    InventorySection? Bank = null,
    EquipmentSection? Equipment = null,
    ProfessionsSection? Professions = null,
    CurrencySnapshot? Currency = null,
    AccountAlias? AccountAlias = null,
    SourceCharacterKey? SourceCharacterKey = null,
    ExportedMountJournal? Mounts = null,
    InventorySection? Mail = null,
    AuctionSection? Auctions = null,
    ExportedClientBuild? ClientBuild = null,
    CurrencyBalanceSnapshot? CurrencyBalances = null,
    CharacterSectionSources? Sources = null,
    DateTimeOffset? FirstObservedAt = null,
    DateTimeOffset? RetiredAt = null,
    DateTimeOffset? ArchivedAt = null,
    CharacterId? LinkedInto = null,
    GameRuleset? ConflictingRuleset = null)
{
    public ExportedCollectionIds? Companions { get; init; }
    public ExportedCollectionIds? Titles { get; init; }
    public ExportedCollectionIds? Toys { get; init; }
    public CharacterRole[]? Roles { get; init; }
    public ExportedRepeatableQuests? RepeatableQuests { get; init; }
    public ExportedQuestItemNeeds? QuestItemNeeds { get; init; }
    public ExportedGatheringNodes? GatheringNodes { get; init; }
    public ExportedQuestRewardOffers? QuestRewardOffers { get; init; }
    public ExportedRareSightings? RareSightings { get; init; }
    public ExportedHunterPets? HunterPets { get; init; }
    public ExportedDisenchantYields? DisenchantYields { get; init; }
    public ExportedInstanceRecaps? InstanceRecaps { get; init; }
    public ExportedRepairQuote? RepairQuote { get; init; }
    public ProfessionSkillLineSection? ProfessionSkillLines { get; init; }
    public ExportedWeaponSkillLines? WeaponSkillLines { get; init; }
    public string? TrackedWeaponType { get; init; }
    public long? GoldReserveCopper { get; init; }
    public DateTimeOffset? GoldReserveSetAt { get; init; }

    internal bool IsOnDifferentRealm(CharacterDetail other) =>
        ClientBuild?.NormalizedRealm is { } realm && !string.IsNullOrWhiteSpace(realm) &&
        other.ClientBuild?.NormalizedRealm is { } otherRealm && !string.IsNullOrWhiteSpace(otherRealm) &&
        !string.Equals(realm, otherRealm, StringComparison.OrdinalIgnoreCase);

    public static async Task<CharacterDetail?> CharacterById(WorkspaceId workspaceId, CharacterId id, IReadModels rm)
    {
        var kept = await rm.GetInstanceById<CharacterDetail>(id.Value);
        if (kept is null || kept.WorkspaceId != workspaceId) return null;
        if (kept.LinkedInto is not null) return kept;
        return LinkedObservations.Combine(kept, await rm.Current<CharacterDetail>(row => row.WorkspaceId == workspaceId && row.LinkedInto == id));
    }

    public static Task<CharacterDetail?> CharacterByIdInWorkspace(CharacterId id, WorkspaceId workspaceId, IReadModels rm) =>
        CharacterById(workspaceId, id, rm);

    public static CharacterDetail? Reduce(WorkspaceItemRemoved removed, CharacterDetail? current) => null;
    public static CharacterDetail? Reduce(CharacterRemovedWithWorkspace removed, CharacterDetail? current) => null;

    public static CharacterDetail? Reduce(TrackedWeaponTypeSet set, CharacterDetail? current) =>
        current is null ? null : current with { TrackedWeaponType = set.WeaponType };

    public static CharacterDetail? Reduce(CharacterRolesSet set, CharacterDetail? current) =>
        current is null ? null : current with { Roles = set.Roles };

    public static CharacterDetail? Reduce(CharacterGoldReserveSet set, CharacterDetail? current, EventContext context) =>
        current is null ? null : current with { GoldReserveCopper = set.ReserveCopper, GoldReserveSetAt = context.Occurred };

    // Archived, or linked into another entry (ADR 0160). RetiredAt is set while either holds: the entry is off the
    // roster, Today and totals, and nothing observed for it is dropped.
    public static CharacterDetail? Reduce(CharacterArchived archived, CharacterDetail? current, EventContext context) =>
        current is null ? null : current with { ArchivedAt = context.Occurred, RetiredAt = current.RetiredAt ?? context.Occurred };

    public static CharacterDetail? Reduce(CharacterRestored restored, CharacterDetail? current) =>
        current is null ? null : current with { ArchivedAt = null, RetiredAt = current.LinkedInto is null ? null : current.RetiredAt };

    public static CharacterDetail? Reduce(CharacterIdentityAbsorbed absorbed, CharacterDetail? current, EventContext context) =>
        current is null ? null : current with { LinkedInto = absorbed.IntoCharacterId, RetiredAt = current.RetiredAt ?? context.Occurred };

    public static CharacterDetail? Reduce(CharacterIdentityReleased released, CharacterDetail? current) =>
        current is null ? null : current with { LinkedInto = null, RetiredAt = current.ArchivedAt };

    public static CharacterDetail? Reduce(CharacterContextSet mapping, CharacterDetail? current) => current is null ? null : current with
    {
        Region = current.Region == GameRegion.Unknown ? mapping.Region ?? current.Region : current.Region,
        Ruleset = current.Ruleset == GameRuleset.Unknown ? mapping.Ruleset ?? current.Ruleset : current.Ruleset,
        Faction = mapping.Faction ?? current.Faction
    };

    public static CharacterDetail Reduce(CharacterObserved observed, CharacterDetail? current, EventContext context)
    {
        if (current is null)
        {
            var id = new CharacterId(Guid.Parse(context.EventSourceId.Value));
            return new(id, observed.WorkspaceId, observed.Name, observed.Class, observed.Race, observed.Level, observed.Faction,
                observed.Region, observed.Ruleset, observed.ObservedAt, observed.IsDemo, [observed.ImportBatchId],
                AccountAlias: observed.AccountAlias, SourceCharacterKey: observed.SourceCharacterKey, FirstObservedAt: observed.ObservedAt);
        }

        if (!current.Batches.Contains(observed.ImportBatchId))
        {
            current = current with { Batches = [.. current.Batches, observed.ImportBatchId] };
        }

        // A first observation that was never recorded stays unknown; a known one only moves back.
        if (current.FirstObservedAt is { } first && observed.ObservedAt < first)
        {
            current = current with { FirstObservedAt = observed.ObservedAt };
        }

        // An observation of a linked alias renames the character but leaves the identity its own stream derives from,
        // so the workspace export still writes each entry under its own source key (ADR 0160).
        var routed = IdentityRoutes.IsRouted(observed, current.Id);

        return observed.ObservedAt < current.LastObservedAt ? current : current with
        {
            Name = observed.Name,
            Class = observed.Class,
            Race = observed.Race,
            Level = observed.Level,
            Faction = string.IsNullOrWhiteSpace(observed.Faction) || observed.Faction == "Unknown" ? current.Faction : observed.Faction,
            Region = observed.Region == GameRegion.Unknown ? current.Region : observed.Region,
            Ruleset = current.Ruleset == GameRuleset.Unknown ? observed.Ruleset : current.Ruleset,
            ConflictingRuleset = current.Ruleset != GameRuleset.Unknown && observed.Ruleset != GameRuleset.Unknown && current.Ruleset != observed.Ruleset
                ? observed.Ruleset : null,
            AccountAlias = routed ? current.AccountAlias : observed.AccountAlias,
            SourceCharacterKey = routed ? current.SourceCharacterKey : observed.SourceCharacterKey,
            LastObservedAt = observed.ObservedAt
        };
    }

    public static CharacterDetail? Reduce(InventorySectionObserved observed, CharacterDetail? current)
    {
        if (current is null) return null;
        if (observed.Container == InventoryContainer.Mail)
        {
            return ShouldReplace(current.Mail, observed) ? current with { Mail = InventoryFrom(observed) } : current;
        }

        if (observed.Container is not (InventoryContainer.Bags or InventoryContainer.Bank)) return current;
        var isBags = observed.Container == InventoryContainer.Bags;
        var sources = current.CandidateSources();
        var before = isBags ? sources.Bags : sources.Bank;
        var after = SourceCandidates.Observe(before, InventoryFrom(observed), section => section.Source, ReplacesInventory);
        return ReferenceEquals(before, after)
            ? current
            : current.WithSources(isBags ? sources with { Bags = after } : sources with { Bank = after });
    }

    /// <summary>
    /// A pin changes which retained observation the character shows; it records and removes no observation (ADR 0151).
    /// </summary>
    public static CharacterDetail? Reduce(SectionSourcePreferenceSet set, CharacterDetail? current)
    {
        if (current is null) return null;
        var sources = current.CandidateSources().WithPin(set.Section, set.Source);

        // Balances an old projection still reads from the copper section stay with the source that observed them.
        return (set.Section == SourcedSection.Gold ? current with { CurrencyBalances = current.ObservedBalances() } : current)
            .WithSources(sources);
    }

    /// <summary>
    /// The latest observation per source and the pins. A character that has one source per section and no pin stores
    /// nothing extra: its sections are the candidates.
    /// </summary>
    internal CharacterSectionSources CandidateSources() => Sources ?? new(
        Currency is null ? [] : [Currency], Professions is null ? [] : [Professions], Bags is null ? [] : [Bags], Bank is null ? [] : [Bank]);

    internal CharacterDetail WithSources(CharacterSectionSources sources) => this with
    {
        Sources = sources.IsImplied ? null : sources,
        Currency = sources.EffectiveGold,
        Professions = sources.EffectiveProfessions,
        Bags = sources.EffectiveBags,
        Bank = sources.EffectiveBank
    };

    public static CharacterDetail? Reduce(AuctionListingsObserved observed, CharacterDetail? current) =>
        current is not null && SectionProvenanceMerge.ShouldReplace(current.Auctions?.Completeness, current.Auctions?.ObservedAt,
            current.Auctions?.Source, observed.Completeness, observed.ObservedAt, observed.Source)
            ? current with { Auctions = new(observed.Completeness, observed.ObservedAt,
                observed.Completeness == SectionCompleteness.Unknown ? null : observed.Listings, observed.Source) }
            : current;

    public static CharacterDetail? Reduce(EquipmentObserved observed, CharacterDetail? current) =>
        current is not null && SectionMerge.ShouldReplace(current.Equipment?.Completeness, current.Equipment?.ObservedAt,
            observed.Completeness, observed.ObservedAt)
            ? current with { Equipment = new(observed.Completeness, observed.ObservedAt, observed.Slots, observed.EmptySlots) }
            : current;

    public static CharacterDetail? Reduce(RepeatableQuestsObserved observed, CharacterDetail? current) =>
        current is null ? null : current with { RepeatableQuests = observed.Evidence.Merge(current.RepeatableQuests) };

    public static CharacterDetail? Reduce(QuestItemNeedsObserved observed, CharacterDetail? current) =>
        current is null ? null : current with { QuestItemNeeds = observed.Evidence.Merge(current.QuestItemNeeds) };

    public static CharacterDetail? Reduce(GatheringNodesObserved observed, CharacterDetail? current) =>
        current is null ? null : current with { GatheringNodes = observed.Evidence.Merge(current.GatheringNodes) };

    public static CharacterDetail? Reduce(QuestRewardOffersObserved observed, CharacterDetail? current) =>
        current is null ? null : current with { QuestRewardOffers = observed.Evidence.Merge(current.QuestRewardOffers) };

    public static CharacterDetail? Reduce(RareSightingsObserved observed, CharacterDetail? current) =>
        current is null ? null : current with { RareSightings = observed.Evidence.Merge(current.RareSightings) };

    public static CharacterDetail? Reduce(HunterPetsObserved observed, CharacterDetail? current) =>
        current is null ? null : current with { HunterPets = observed.Evidence.Merge(current.HunterPets) };

    public static CharacterDetail? Reduce(DisenchantYieldsObserved observed, CharacterDetail? current) =>
        current is null ? null : current with { DisenchantYields = observed.Evidence.Merge(current.DisenchantYields) };

    public static CharacterDetail? Reduce(InstanceRecapsObserved observed, CharacterDetail? current) =>
        current is null ? null : current with { InstanceRecaps = observed.Evidence.Merge(current.InstanceRecaps) };

    public static CharacterDetail? Reduce(RepairQuoteObserved observed, CharacterDetail? current) =>
        current is not null && (current.RepairQuote is null || observed.Quote.ObservedAt >= current.RepairQuote.ObservedAt)
            ? current with { RepairQuote = observed.Quote }
            : current;

    public static CharacterDetail? Reduce(ProfessionSkillLinesObserved observed, CharacterDetail? current) =>
        current is not null && (current.ProfessionSkillLines is null || observed.Evidence.ObservedAt >= current.ProfessionSkillLines.ObservedAt)
            ? current with { ProfessionSkillLines = new(observed.Evidence.Completeness, observed.Evidence.ObservedAt, observed.Evidence.Lines) }
            : current;

    public static CharacterDetail? Reduce(WeaponSkillLinesObserved observed, CharacterDetail? current) =>
        current is not null && (current.WeaponSkillLines is null || observed.Evidence.ObservedAt >= current.WeaponSkillLines.ObservedAt)
            ? current with { WeaponSkillLines = observed.Evidence }
            : current;

    public static CharacterDetail? Reduce(ProfessionsObserved observed, CharacterDetail? current)
    {
        if (current is null) return null;
        var sources = current.CandidateSources();
        var professions = SourceCandidates.Observe(
            sources.Professions, new ProfessionsSection(observed.Completeness, observed.ObservedAt, observed.Skills, observed.Source),
            section => section.Source,
            (prior, incoming) => SectionMerge.ShouldReplace(prior?.Completeness, prior?.ObservedAt, incoming.Completeness, incoming.ObservedAt));
        return ReferenceEquals(professions, sources.Professions) ? current : current.WithSources(sources with { Professions = professions });
    }

    public static CharacterDetail? Reduce(CharacterCollectionsObserved observed, CharacterDetail? current) =>
        current is null ? null : current with
        {
            Companions = Newer(current.Companions, observed.Companions),
            Titles = Newer(current.Titles, observed.Titles),
            Toys = Newer(current.Toys, observed.Toys)
        };

    static ExportedCollectionIds? Newer(ExportedCollectionIds? current, ExportedCollectionIds? incoming) =>
        incoming is not null && SectionMerge.ShouldReplace(current?.Completeness, current?.ObservedAt, incoming.Completeness, incoming.ObservedAt)
            ? incoming : current;

    public static CharacterDetail? Reduce(MountJournalObserved observed, CharacterDetail? current) =>
        current is not null && SectionMerge.ShouldReplace(current.Mounts?.Completeness, current.Mounts?.ObservedAt,
            observed.Snapshot.Completeness, observed.Snapshot.ObservedAt)
            ? current with { Mounts = observed.Snapshot } : current;

    public static CharacterDetail? Reduce(ClientBuildObserved observed, CharacterDetail? current) =>
        current is not null && SectionMerge.ShouldReplace(current.ClientBuild?.Completeness, current.ClientBuild?.ObservedAt,
            observed.Snapshot.Completeness, observed.Snapshot.ObservedAt)
            ? current with { ClientBuild = observed.Snapshot } : current;

    public static CharacterDetail? Reduce(CurrencyObserved observed, CharacterDetail? current)
    {
        if (current is null) return null;
        var incoming = new CurrencySnapshot(observed.Completeness, observed.ObservedAt, observed.Copper, observed.Source, observed.Currencies);
        var sources = current.CandidateSources();
        var gold = SourceCandidates.Observe(sources.Gold, incoming, snapshot => snapshot.Source,
            (prior, next) => SectionProvenanceMerge.ShouldReplace(prior?.Completeness, prior?.ObservedAt, prior?.Source,
                next.Completeness, next.ObservedAt, next.Source));
        var balances = MergeBalances(current.ObservedBalances(), observed.HasIndependentBalances ? null : LegacyBalances(incoming));
        return ReferenceEquals(gold, sources.Gold) && balances == current.CurrencyBalances
            ? current
            : (current with { CurrencyBalances = balances }).WithSources(sources with { Gold = gold });
    }

    internal CurrencyBalanceSnapshot? ObservedBalances() => CurrencyBalances ?? LegacyBalances(Currency);

    // Old events and previously projected characters carry these rows in the copper section.
    static CurrencyBalanceSnapshot? LegacyBalances(CurrencySnapshot? snapshot) =>
        snapshot is { Completeness: not SectionCompleteness.Unknown, Currencies: { } rows } && rows.Any()
            ? new(SectionCompleteness.Partial, snapshot.ObservedAt, [.. rows.Select(ObservedCurrencyBalance.FromLegacy)], snapshot.Source)
            : null;

    public static CharacterDetail? Reduce(CurrencyBalancesObserved observed, CharacterDetail? current) =>
        current is null ? null : current with
        {
            CurrencyBalances = MergeBalances(current.ObservedBalances(), new(observed.Completeness, observed.ObservedAt, observed.Balances, observed.Source))
        };

    static CurrencyBalanceSnapshot? MergeBalances(CurrencyBalanceSnapshot? prior, CurrencyBalanceSnapshot? incoming) =>
        incoming is not null && SectionProvenanceMerge.ShouldReplace(prior?.Completeness, prior?.ObservedAt, prior?.Source,
            incoming.Completeness, incoming.ObservedAt, incoming.Source) ? incoming : prior;

    static bool ShouldReplace(InventorySection? current, InventorySectionObserved observed) =>
        SectionProvenanceMerge.ShouldReplace(current?.Completeness, current?.ObservedAt, current?.Source,
            observed.Completeness, observed.ObservedAt, observed.Source);

    static bool ReplacesInventory(InventorySection? current, InventorySection incoming) =>
        SectionProvenanceMerge.ShouldReplace(current?.Completeness, current?.ObservedAt, current?.Source,
            incoming.Completeness, incoming.ObservedAt, incoming.Source);

    static InventorySection InventoryFrom(InventorySectionObserved observed) =>
        new(observed.Completeness, observed.ObservedAt, observed.Completeness == SectionCompleteness.Unknown ? null : observed.Items, observed.Source);
}

public record InventorySection(SectionCompleteness Completeness, DateTimeOffset? ObservedAt, IEnumerable<ObservedItem>? Items, string? Source = null);

public record AuctionSection(SectionCompleteness Completeness, DateTimeOffset? ObservedAt, IEnumerable<ObservedAuctionListing>? Listings, string? Source = null);

[ReadModel]
public record CharacterEquipment(CharacterId Id, EquipmentSection? Equipment, ExportedRepairQuote? RepairQuote = null)
{
    public static ISubject<IEnumerable<CharacterEquipment>> EquipmentInWorkspace(WorkspaceId workspaceId, IReadModels rm) =>
        LinkedObservations.Observe(workspaceId, rm)
            .Select(characters => characters.Where(character => character.Equipment is not null || character.RepairQuote is not null))
            .Select(characters => characters.Select(character => new CharacterEquipment(character.Id, character.Equipment, character.RepairQuote)))
            .AsLiveQuery();
}

public record EquipmentSection(
    SectionCompleteness Completeness,
    DateTimeOffset? ObservedAt,
    IEnumerable<EquippedItem> Slots,
    int[]? EmptySlots = null);

public record ProfessionsSection(SectionCompleteness Completeness, DateTimeOffset? ObservedAt, IEnumerable<ObservedProfession> Skills, string? Source = null);

[ReadModel]
public record CurrencyBalanceSnapshot(SectionCompleteness Completeness, DateTimeOffset? ObservedAt, ObservedCurrencyBalance[] Balances, string? Source)
{
    public static async Task<CurrencyBalanceSnapshot?> CurrencyBalancesOnCharacter(WorkspaceId workspaceId, CharacterId id, IReadModels rm) =>
        (await CharacterDetail.CharacterById(workspaceId, id, rm))?.ObservedBalances();
}

public record CurrencySnapshot(SectionCompleteness Completeness, DateTimeOffset? ObservedAt, Copper? Copper,
    string? Source = null, IEnumerable<ObservedCurrency>? Currencies = null);

/// <summary>
/// What each source last said about the sections several sources observe, and which source the player pinned for
/// each (ADR 0151). In every array the first entry is the one the merge rule chose.
/// </summary>
public record CharacterSectionSources(
    CurrencySnapshot[] Gold,
    ProfessionsSection[] Professions,
    InventorySection[] Bags,
    InventorySection[] Bank,
    string? PinnedGold = null,
    string? PinnedProfessions = null,
    string? PinnedBags = null,
    string? PinnedBank = null)
{
    /// <summary>Whether the character's own sections say all of this, so nothing needs to be stored beside them.</summary>
    internal bool IsImplied => Gold.Length <= 1 && Professions.Length <= 1 && Bags.Length <= 1 && Bank.Length <= 1 &&
        PinnedGold is null && PinnedProfessions is null && PinnedBags is null && PinnedBank is null;

    internal CurrencySnapshot? EffectiveGold => SourceCandidates.Effective(Gold, PinnedGold, snapshot => snapshot.Source, IsUsable);

    internal ProfessionsSection? EffectiveProfessions =>
        SourceCandidates.Effective(Professions, PinnedProfessions, section => section.Source, IsUsable);

    internal InventorySection? EffectiveBags => SourceCandidates.Effective(Bags, PinnedBags, section => section.Source, IsUsable);

    internal InventorySection? EffectiveBank => SourceCandidates.Effective(Bank, PinnedBank, section => section.Source, IsUsable);

    /// <summary>A copper amount that was observed. A source that saw no amount cannot be followed for gold.</summary>
    internal static bool IsUsable(CurrencySnapshot snapshot) => snapshot is { Completeness: not SectionCompleteness.Unknown, Copper: not null };

    internal static bool IsUsable(ProfessionsSection section) => section.Completeness != SectionCompleteness.Unknown;

    internal static bool IsUsable(InventorySection section) => section is { Completeness: not SectionCompleteness.Unknown, Items: not null };

    internal string? Pinned(SourcedSection section) => section switch
    {
        SourcedSection.Gold => PinnedGold,
        SourcedSection.Professions => PinnedProfessions,
        SourcedSection.Bags => PinnedBags,
        SourcedSection.Bank => PinnedBank,
        _ => null
    };

    internal CharacterSectionSources WithPin(SourcedSection section, string? source)
    {
        var pinned = string.IsNullOrWhiteSpace(source) ? null : source;
        return section switch
        {
            SourcedSection.Gold => this with { PinnedGold = pinned },
            SourcedSection.Professions => this with { PinnedProfessions = pinned },
            SourcedSection.Bags => this with { PinnedBags = pinned },
            SourcedSection.Bank => this with { PinnedBank = pinned },
            _ => this
        };
    }
}
