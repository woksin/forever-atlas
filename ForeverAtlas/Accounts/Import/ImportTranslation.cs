using ForeverAtlas.Agenda.PlaySessions.Observing;
using ForeverAtlas.Characters.WeaponSkills.Observing;
using ForeverAtlas.Progression.Gear.ItemSets.Observing;
using ForeverAtlas.Agenda.Repeatables.Observing;
using ForeverAtlas.Characters.Preparation;
using ForeverAtlas.Progression.Quests.RewardChoices;
using ForeverAtlas.Farming.Gathering.Observing;
using ForeverAtlas.Progression.Quests.ItemNeeds;
using ForeverAtlas.Workshop.Enchanting.Yields;
using ForeverAtlas.Characters.Pets.Roster;
using ForeverAtlas.Progression.Sightings.Observing;
using ForeverAtlas.Accounts.Import.AddonCost;
using ForeverAtlas.Agenda.WorldBuffs;
using ForeverAtlas.Characters.Identity;
using ForeverAtlas.Farming.LootLog.OwnLoot;
using ForeverAtlas.Progression.Instances.Recaps;
using ForeverAtlas.Progression.Quests.Watching;
using ForeverAtlas.Progression.Training.Visits;
using ForeverAtlas.Professions.Cooldowns.Record;
using ForeverAtlas.Professions.Matrix;
using ForeverAtlas.Professions.Matrix.SkillLines;
using ForeverAtlas.Professions.Recipes.Bands;
using ForeverAtlas.Professions.Recipes.Observing;
using ForeverAtlas.Settings.Coverage.ObserverErrors;
using ForeverAtlas.Workshop.Crafting.VendorSightings;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Accounts.Import;

public static class ImportTranslation
{
    /// <summary>Translates an account export into the events it records.</summary>
    /// <param name="workspaceId">The workspace.</param>
    /// <param name="export">The export.</param>
    /// <param name="isDemo">Whether the export is demo data.</param>
    /// <param name="viaConnector">Whether the connector sent it.</param>
    /// <param name="route">Resolves a derived identity to the character it is recorded on; a confirmed link sends an alias to its kept character (ADR 0160).</param>
    /// <returns>The events, each with the stream it belongs to.</returns>
    public static IEnumerable<EventForEventSourceId> Translate(
        WorkspaceId workspaceId, AccountExport export, bool isDemo, bool? viaConnector = null, Func<CharacterId, CharacterId>? route = null)
    {
        route ??= IdentityRoutes.None;
        BatchKey batchKey = export.BatchId;
        var batchId = ImportBatchId.For(workspaceId, batchKey);
        var characters = export.Characters.ToArray();
        yield return new(batchId, new AccountExportImported(
            workspaceId, batchKey, export.AccountAlias, export.Source.Id, export.Source.Version,
            export.Source.ExportGeneration, export.Game.Build, export.ExportedAt, characters.Length, isDemo, viaConnector));

        foreach (var character in characters)
        {
            // The identity the export derives, and the character a confirmed link records it on (ADR 0160).
            var sourceId = CharacterId.For(workspaceId, export.AccountAlias, character.SourceCharacterKey);
            var id = route(sourceId);
            yield return new(id, new CharacterObserved(
                workspaceId, batchId, export.AccountAlias, character.SourceCharacterKey, character.Name,
                character.Class, character.Race, character.Level, character.Faction, character.Region ?? export.Game.Region,
                character.Ruleset ?? export.Game.Ruleset, character.ObservedAt, isDemo));
            // Own-character evidence must stay on its exact source character, not a different routed record.
            var exactAddonSource = id == sourceId && ExportedOwnLoot.FromSupportedSource(export.Source.Id);
            if ((isDemo || exactAddonSource) && character.Sections.RepeatableQuests is { } repeatables && repeatables.IsValid())
                yield return new(id, new RepeatableQuestsObserved(batchId, repeatables));
            if (!isDemo && exactAddonSource)
            {
                foreach (var fact in OwnCharacterEvidenceOf(workspaceId, batchId, character.Sections).Concat(AuctionPostsOf(batchId, export.Source.Id, character.Sections.AuctionPosts)))
                    yield return new(id, fact);
                if (character.Sections.ActiveBuffs is { } snapshot && snapshot.IsValid())
                    yield return new(id, new ActiveBuffsObserved(workspaceId, batchId, snapshot));
                if (viaConnector != true && character.Sections.PersonalWorldBuffs is { } log && log.IsValid())
                    yield return new(id, new PersonalWorldBuffGainsObserved(workspaceId, batchId, log));
                if (character.Sections.RecipeBands is { } bands && bands.IsValid())
                    yield return new(RecipeDifficultyBands.Stream(workspaceId, id), new RecipeDifficultyBandsObserved(workspaceId, id, batchId, bands));
            }
            if ((isDemo || exactAddonSource) && character.Sections.ItemSetProgress is { } sets && sets.IsValid())
                yield return new(ItemSetProgressObserved.Stream(workspaceId, id), new ItemSetProgressObserved(workspaceId, id, batchId, sets));
            // Keep receipts on the observed character; linked identities are combined only for display.
            if ((isDemo || ExportedOwnLoot.FromSupportedSource(export.Source.Id)) &&
                character.Sections.PlaySessions is { Version: ExportedPlaySessions.CurrentVersion, Receipts.Length: > 0 } sessions)
                yield return new(PlaySessionsObserved.Stream(workspaceId, sourceId), new PlaySessionsObserved(workspaceId, sourceId, batchId, sessions.Receipts));
            var (companions, titles, toys) = CollectionIds(character.Sections, export.Source.Id);
            if (companions is not null || titles is not null || toys is not null)
                yield return new(id, new CharacterCollectionsObserved(batchId, companions, titles, toys));
            foreach (var fact in SectionsOf(batchId, export.Source.Id, character.Sections)
                .Concat(WorldBuffsOf(workspaceId, batchId, export, character.Sections))
                .Concat(CharacterEvidenceOf(workspaceId, batchId, export, character))
                .Concat(StorageCapacityOf(workspaceId, batchId, export.Source.Id, character.Sections))
                .Concat(AddonCostOf(workspaceId, batchId, export.Source.Id, character.Sections.AddonCost)))
            {
                yield return new(id, fact);
            }

            foreach (var observation in RecipesOf(workspaceId, batchId, id, export.Source.Id, character.Sections.Recipes))
            {
                yield return observation;
            }

            foreach (var outcome in AuctionMailOf(workspaceId, batchId, sourceId, id, character.Sections.AuctionMail, isDemo))
            {
                yield return outcome;
            }
        }

        foreach (var timers in WorldBuffTimersOf(workspaceId, batchId, export))
        {
            yield return timers;
        }

        if (!isDemo)
        {
            foreach (var transfer in ExportedOwnMailTransfer.Observations(workspaceId, export, characters, route))
            {
                yield return transfer;
            }
        }
    }

    static (ExportedCollectionIds?, ExportedCollectionIds?, ExportedCollectionIds?) CollectionIds(ExportedSections sections, SourceName source) =>
        ExportedCollectionIds.FromSupportedSource(source)
            ? (Valid(sections.Companions), Valid(sections.Titles), Valid(sections.Toys)) : default;

    static ExportedCollectionIds? Valid(ExportedCollectionIds? section) => section?.IsValid() == true ? section : null;

    static IEnumerable<StorageContainerCapacityObserved> StorageCapacityOf(
        WorkspaceId workspaceId, ImportBatchId batchId, SourceName source, ExportedSections sections)
    {
        if (sections.Bags is { CapacityDate: { } bagsAt, Capacity: { } bags } bagSection && bagSection.HasValidCapacity(InventoryContainer.Bags))
            yield return new(WorkspaceId: workspaceId, BatchId: batchId, Section: InventoryContainer.Bags, ObservedAt: bagsAt,
                Capacity: bags, Source: CapacitySource(bagSection, source));
        if (sections.Bank is { CapacityDate: { } bankAt, Capacity: { } bank } bankSection && bankSection.HasValidCapacity(InventoryContainer.Bank))
            yield return new(WorkspaceId: workspaceId, BatchId: batchId, Section: InventoryContainer.Bank, ObservedAt: bankAt,
                Capacity: bank, Source: CapacitySource(bankSection, source));
    }

    static IEnumerable<CharacterAddonCostObserved> AddonCostOf(WorkspaceId workspaceId, ImportBatchId batchId, SourceName source, ExportedAddonCost? cost) =>
        (source.Value is "forever-atlas-addon" or AccountExport.WorkspaceSnapshotSource) && cost is not null && cost.IsValid()
            ? [new(workspaceId, batchId, cost)]
            : [];

    static IEnumerable<AuctionPostsObserved> AuctionPostsOf(ImportBatchId batchId, SourceName source, ExportedAuctionPosts? posts)
    {
        if (posts is { ObservedAt: { } observedAt, Posts.Length: > 0 } && posts.IsValid())
            yield return new(batchId, observedAt, posts.Posts, source);
    }

    static IEnumerable<object> OwnCharacterEvidenceOf(WorkspaceId workspaceId, ImportBatchId batchId, ExportedSections sections)
    {
        if (sections.QuestItemNeeds is { } questItemNeeds && questItemNeeds.IsValid())
            yield return new QuestItemNeedsObserved(batchId, questItemNeeds);
        if (sections.GatheringNodes is { } gatheringNodes && gatheringNodes.IsValid())
            yield return new GatheringNodesObserved(batchId, gatheringNodes);
        if (sections.QuestRewardOffers is { } questRewardOffers && questRewardOffers.IsValid())
            yield return new QuestRewardOffersObserved(batchId, questRewardOffers);
        if (sections.RareSightings is { } sightings && sightings.IsValid())
            yield return new RareSightingsObserved(batchId, sightings);
        if (sections.HunterPets is { } pets && pets.IsValid())
            yield return new HunterPetsObserved(batchId, pets);
        if (sections.DisenchantYields is { } yields && yields.IsValid())
            yield return new DisenchantYieldsObserved(batchId, yields);
        if (sections.InstanceRecaps is { } recaps && recaps.IsValid())
            yield return new InstanceRecapsObserved(batchId, recaps);
        if (sections.OwnLoot is { } loot && loot.IsValid())
            yield return new OwnLootObserved(workspaceId, batchId, loot);
    }

    static IEnumerable<object> CharacterEvidenceOf(WorkspaceId workspaceId, ImportBatchId batchId, AccountExport export, ExportedCharacter character)
    {
        var sections = character.Sections;
        if (sections.InstanceEntries is { } entries)
            yield return new InstanceEntriesObserved(workspaceId, export.AccountAlias, batchId,
                export.Source.Id, entries.ObservedAt, entries.Entries);
        if (sections.PlayedTime is { } playedTime)
            yield return new PlayedTimeObserved(workspaceId, export.AccountAlias, batchId,
                export.Source.Id, playedTime.ObservedAt, playedTime.Snapshots);
        if (sections.XpGains is { } experience)
            yield return new XpGainsObserved(workspaceId, batchId, experience.ObservedAt, experience.Spans);
        if (sections.TrainerVisits is { } trainers)
            yield return new TrainerVisitsObserved(workspaceId, batchId, trainers);
        if (sections.WatchedQuests is { } watches)
            yield return new WatchedQuestsObserved(workspaceId, batchId, watches);
        if (sections.Deaths is { } deaths)
            yield return new DeathsObserved(workspaceId, batchId, deaths.ObservedAt, deaths.Records);
        if (sections.OutgoingMail is { } outgoing)
            yield return new OutgoingMailObserved(workspaceId, batchId, export.Source.Id, outgoing.ObservedAt, outgoing.Records);
        if (sections.PvpProgress is { } pvp)
            yield return new PvpProgressObserved(workspaceId, batchId, export.Source.Id, pvp);
        if (sections.ClientBuild is { } clientBuild)
            yield return new ClientBuildObserved(batchId, clientBuild);
        if (export.Source.Id.Value is not ("forever-atlas-addon" or AccountExport.WorkspaceSnapshotSource)) yield break;
        if (sections.RecipeVendorSightings is { } vendors && vendors.IsValid())
            yield return new RecipeVendorSightingsObserved(workspaceId, batchId, vendors);
        if (sections.ProfessionSkillLines is { } lines && lines.IsValid())
            yield return new ProfessionSkillLinesObserved(batchId, lines);
        if (sections.WeaponSkillLines is { } skills && skills.IsValid())
            yield return new WeaponSkillLinesObserved(batchId, skills);
        if (sections.GuildBank is { } guildBank && guildBank.IsValid())
            yield return new GuildBankTabsObserved(workspaceId, batchId, guildBank);
        if (sections.ObserverErrors is { } errors && errors.IsValid())
            yield return new AddonObserverErrorsObserved(workspaceId, batchId, errors);
        if (sections.RealmClock is { } clock && clock.IsValid())
            yield return new RealmClockObserved(workspaceId, batchId, character.Region ?? export.Game.Region, clock);
        if (sections.Hearth is { } hearth && hearth.IsValid())
            yield return new CharacterHearthObserved(workspaceId, batchId, hearth);
        if (sections.FlightMaps is { } maps && ExportedFlightMap.ValidCollection(maps))
            foreach (var map in maps)
                yield return new CharacterFlightMapObserved(workspaceId, batchId, map);
    }

    static IEnumerable<object> WorldBuffsOf(WorkspaceId workspaceId, ImportBatchId batchId, AccountExport export, ExportedSections sections) =>
        sections.WorldBuffs is { ObservedAt: { } observedAt } buffs
            ? [new WorldBuffsObserved(workspaceId, export.AccountAlias, batchId, OriginalSource(export, buffs.Source), buffs.Completeness, observedAt, buffs.Buffs)]
            : [];

    static IEnumerable<EventForEventSourceId> WorldBuffTimersOf(WorkspaceId workspaceId, ImportBatchId batchId, AccountExport export) =>
        export.WorldBuffTimers is { } timers && timers.Events.Any()
            ? [new(WorldBuffTimerLogId.For(workspaceId, export.AccountAlias), new WorldBuffTimersObserved(workspaceId, export.AccountAlias, batchId,
                [.. timers.Events.Select(timer => timer with { Source = OriginalSource(export, timer.Source) })]))]
            : [];

    // Only Forever Atlas's own workspace snapshot may name the source an observation first came from.
    static SourceName OriginalSource(AccountExport export, SourceName? original) =>
        export.Source.Id.Value == AccountExport.WorkspaceSnapshotSource && original is not null ? original : export.Source.Id;

    static IEnumerable<EventForEventSourceId> RecipesOf(
        WorkspaceId workspaceId, ImportBatchId batchId, CharacterId characterId, SourceName source, ExportedRecipes? section)
    {
        if (source.Value != "forever-atlas-addon" || section is null || !section.IsValid())
        {
            yield break;
        }

        foreach (var book in section.Books)
        {
            var profession = ProfessionKeys.ForRecipeCatalog(book.ProfessionKey);
            foreach (var recipe in book.Recipes.DistinctBy(recipe => recipe.Key))
            {
                yield return new(ObservedRecipeIdentity.Stream(workspaceId, characterId, profession, recipe.Key), new KnownRecipeObserved(
                    workspaceId, characterId, batchId, source, profession, book.Name, book.Rank, book.MaxRank, book.ObservedAt, recipe));
                if (recipe.ReadyAt is { } readyAt)
                {
                    var catalogId = ObservedRecipeIdentity.CatalogId(profession, recipe);
                    yield return new(characterId, new AddonRecipeCooldownObserved(batchId, profession,
                        ObservedRecipeIdentity.CooldownGroup(catalogId), recipe.Name, readyAt, book.ObservedAt));
                }
            }
        }
    }

    // Each mail is its own event source. Later exports that carry the same record address the same source.
    // The source is keyed by the character the export derives, never by where a link routes it: a mail first seen
    // before a link and seen again after it is still one stream, so it is counted once (ADR 0160). The payload
    // names the character the mail is attributed to, which is the routed one.
    static IEnumerable<EventForEventSourceId> AuctionMailOf(
        WorkspaceId workspaceId, ImportBatchId batchId, CharacterId sourceCharacterId, CharacterId characterId, ExportedAuctionMail? section, bool isDemo)
    {
        foreach (var record in (section?.Records ?? []).Where(record => record is not null && record.IsValid()).DistinctBy(record => record.RecordId))
        {
            var id = AuctionMailRecordId.For(workspaceId, sourceCharacterId, record.RecordId);
            yield return record.Kind == AuctionMailKind.Sale
                ? new EventForEventSourceId(id, new PersonalAuctionSaleObserved(
                    workspaceId, batchId, characterId, record.RecordId, record.ItemName, record.ItemId, record.Quantity,
                    record.BidCopper, record.DepositCopper!.Value, record.FeeCopper!.Value, record.NetProceedsCopper()!.Value,
                    record.IsPending, record.FirstSeenAt, record.ExpiresAt, isDemo))
                : new EventForEventSourceId(id, new PersonalAuctionPurchaseObserved(
                    workspaceId, batchId, characterId, record.RecordId, record.ItemName, record.ItemId, record.Quantity,
                    record.BidCopper, record.FirstSeenAt, record.ExpiresAt, isDemo));
        }
        foreach (var record in (section?.Returns ?? []).Where(record => record is not null && record.IsValid()).DistinctBy(record => record.RecordId))
        {
            var id = AuctionMailRecordId.For(workspaceId, sourceCharacterId, record.RecordId);
            yield return record.Kind == AuctionMailKind.Expired
                ? new EventForEventSourceId(id, new PersonalAuctionExpiryObserved(
                    workspaceId, batchId, characterId, record.RecordId, record.ItemName, record.ItemId,
                    record.FirstSeenAt, record.ExpiresAt, isDemo, record.Quantity))
                : new EventForEventSourceId(id, new PersonalAuctionCancellationObserved(
                    workspaceId, batchId, characterId, record.RecordId, record.ItemName, record.ItemId,
                    record.FirstSeenAt, record.ExpiresAt, isDemo, record.Quantity));
        }
    }

    static SourceName CapacitySource(ExportedInventory section, SourceName source) =>
        source.Value == AccountExport.WorkspaceSnapshotSource && section.CapacitySource is { } stored ? new(stored) : source;

    internal static IEnumerable<object> SectionsOf(ImportBatchId batchId, SourceName source, ExportedSections sections)
    {
        if (sections.Bags is { } bags)
        {
            yield return new InventorySectionObserved(batchId, InventoryContainer.Bags, bags.Completeness, bags.ObservedAt,
                bags.Items?.Select(item => item.WithBindingRestriction()).ToArray() ?? [], source.Value);
        }

        if (sections.Bank is { } bank)
        {
            yield return new InventorySectionObserved(batchId, InventoryContainer.Bank, bank.Completeness, bank.ObservedAt, bank.Items ?? [], source.Value);
        }

        if (sections.Mail is { } mail)
        {
            yield return new InventorySectionObserved(batchId, InventoryContainer.Mail, mail.Completeness, mail.ObservedAt, mail.Items ?? [], source.Value);
            if (mail.Mails is not null && mail.HasValidInbox())
            {
                var inboxSource = source.Value == AccountExport.WorkspaceSnapshotSource ? mail.Inbox?.Source ?? source.Value : source.Value;
                yield return new MailExpiriesObserved(ImportBatchId: batchId, Completeness: mail.InboxCompleteness,
                    ObservedAt: mail.InboxDate, Mails: mail.Mails, Source: inboxSource, AttachedMoneyComplete: mail.Inbox?.AttachedMoneyComplete);
            }
        }

        if (sections.Auctions is { } auctions)
        {
            yield return new AuctionListingsObserved(batchId, auctions.Completeness, auctions.ObservedAt, auctions.Listings ?? [], source.Value);
        }

        if (sections.Lockouts is { } lockouts)
        {
            yield return new LockoutsObserved(batchId, source, lockouts.Completeness, lockouts.ObservedAt, lockouts.Instances ?? []);
        }

        if (sections.Equipment is { } equipment)
        {
            yield return new EquipmentObserved(batchId, equipment.Completeness, equipment.ObservedAt, equipment.Slots ?? [], equipment.EmptySlots);
        }

        if (sections.RepairQuote is { } quote)
        {
            yield return new RepairQuoteObserved(batchId, quote);
        }

        if (sections.Professions is { } professions)
        {
            yield return new ProfessionsObserved(batchId, professions.Completeness, professions.ObservedAt, professions.Skills ?? [], source.Value);
        }

        if (sections.CurrencyBalances is { } balances)
        {
            var original = source.Value == AccountExport.WorkspaceSnapshotSource ? balances.Source : source.Value;
            yield return new CurrencyBalancesObserved(batchId, balances.Completeness, balances.ObservedAt, balances.Balances, original);
        }

        if (sections.Currency is { } currency)
        {
            yield return new CurrencyObserved(batchId, currency.Completeness, currency.ObservedAt, currency.Copper, currency.Currencies,
                source.Value, sections.CurrencyBalances is not null);
        }

        if (sections.Mounts is { } mounts)
        {
            yield return new MountJournalObserved(batchId, mounts);
        }

        if (sections.ForeverProgression is { } progression)
        {
            yield return new ForeverProgressionObserved(batchId, source, progression);
        }

        if (sections.Quests is { } quests)
        {
            yield return new QuestStateObserved(batchId, quests.Completeness, quests.ObservedAt, quests.Completed ?? [], quests.Active ?? [],
                source.Value, quests.ActiveNames,
                quests.Active is null ? null : quests.ActiveObservedAt, quests.Completed is null ? null : quests.CompletedObservedAt);
        }

        if (sections.Reputation is { } reputation)
        {
            yield return new ReputationObserved(batchId, reputation.Completeness, reputation.ObservedAt, reputation.Factions ?? [], reputation.Standings);
        }

        if (sections.Talents is { } talents)
        {
            yield return new TalentsObserved(batchId, talents.Completeness, talents.ObservedAt, talents.Tabs, talents.UnspentPoints);
        }

        if (sections.Attunements is { } attunements)
        {
            yield return new AttunementStateObserved(batchId, attunements.Completeness, attunements.ObservedAt, attunements.Attunements ?? []);
        }
    }
}
