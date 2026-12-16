using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using ForeverAtlas.Accounts.Import.AddonCost;
using ForeverAtlas.Progression.Quests.Watching;

using ForeverAtlas.Farming.LootLog.OwnLoot;

namespace ForeverAtlas.Accounts.Import.SavedVariables;

public sealed record NormalizationResult(AccountExport? AccountExport, IReadOnlyList<string> Warnings, IReadOnlyList<string> Errors)
{
    internal LayoutDifference? Difference { get; init; }
}

public static class ForeverAtlasSavedVariablesNormalizer
{
    internal const int SupportedSchema = 1;

    const int MaximumMailItems = 256;
    const int MaximumMailRows = MailExpiry.MaximumRows;
    const int MaximumAuctionListings = 150;
    const int MaximumLockouts = 100;
    const int MaximumSectionsPerCharacter = 128;

    public static NormalizationResult Normalize(IReadOnlyDictionary<string, LuaValue> assignments)
    {
        var warnings = new List<string>();
        try
        {
            if (!assignments.TryGetValue("ForeverAtlasDB", out var savedVariables) || savedVariables is not LuaTable root)
            {
                throw new InvalidSavedVariablesException("ForeverAtlasDB must be a table. Choose the Forever Atlas SavedVariables file.");
            }

            // Private group history never enters the account export, relative to workspace consent or otherwise.
            if (assignments.Keys.Any(key => key is not ("ForeverAtlasDB" or AtlasPrivateSavedVariables.Assignment)))
            {
                warnings.Add("Ignored assignments outside ForeverAtlasDB.");
            }

            return new(NormalizeRoot(new SavedVariablesFields(root, "ForeverAtlasDB", warnings)), warnings, []);
        }
        catch (InvalidSavedVariablesException error)
        {
            return new(null, warnings, [error.Message]) { Difference = error.Difference };
        }
    }

    static AccountExport NormalizeRoot(SavedVariablesFields root)
    {
        var schema = root.Integer("schema");
        if (schema != SupportedSchema)
        {
            throw new InvalidSavedVariablesException(FormattableString.Invariant($"unsupported addon schema {schema}; update Forever Atlas"));
        }

        var version = root.Text("addonVersion");
        var alias = root.Text("accountToken");
        var deviceId = root.Text("deviceId");
        var generation = root.Integer("exportGeneration");
        var build = root.Text("gameBuild");
        var exportedAt = root.Timestamp("exportedAt");
        var characters = root.Characters();
        var items = ItemInfoFields.Normalize(root);
        var lootLog = LootLogFields.Normalize(root);
        var calendar = ClientObservationFields.Calendar(root.OptionalObject("eventCalendar"));
        var capabilities = ClientObservationFields.Capabilities(root.OptionalObject("apiCapabilities"));
        var questList = TrainerAndQuestFields.QuestList(root.OptionalObject("watchedQuestList"));
        root.Ignore("repeatableQuestAssumptions"); // Local configuration; only projected quest assumptions are imported.
        root.Ignore("knownCharacters"); // Private login roster; only completed receipts leave the addon.
        root.WarnAboutUnknownFields();
        return new(1, $"addon:{deviceId}:{generation.ToString(CultureInfo.InvariantCulture)}", deviceId, alias,
            new("forever-atlas-addon", version, generation), new("Forever", GameRegion.Unknown, GameRuleset.Unknown, build),
            exportedAt, characters.Select(character => NormalizeCharacter(character.Key, character.Value, questList)).ToArray(), items, lootLog,
            EventCalendar: calendar, ApiCapabilities: capabilities);
    }

    internal static SourceCharacterKey SourceKeyFor(string key) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(key))).Substring(0, 32);

    static ExportedCharacter NormalizeCharacter(string key, SavedVariablesFields fields, ExportedWatchedQuests? questList)
    {
        var name = fields.Text("name");
        var @class = fields.OptionalText("class");
        var race = fields.OptionalText("race");
        var level = fields.OptionalInt32("level");
        var faction = fields.OptionalText("faction");
        var observedAt = fields.Timestamp("observedAt");
        var region = Region(fields.OptionalText("region"));
        var ruleset = Ruleset(fields.OptionalText("ruleset"));
        var sections = NormalizeSections(fields.OptionalObject("sections"), questList);
        fields.WarnAboutUnknownFields();
        return new(SourceKeyFor(key), name, @class, race, level, faction, observedAt, sections, region, ruleset);
    }

    static ExportedInstanceEntries InstanceEntries(SavedVariablesFields section, SectionCompleteness completeness, DateTimeOffset? observedAt)
    {
        if (section.Int32("version") != ExportedInstanceEntries.CurrentVersion)
        {
            throw section.Shape("version", "is unsupported; update Forever Atlas", "supportedVersion", "unsupportedVersion");
        }

        var entries = section.Array("entries", fields => new ObservedInstanceEntry(
            fields.Text("recordId"), fields.OptionalText("name"), fields.OptionalInt32("instanceId"),
            fields.OptionalInt32("difficultyId"), fields.OptionalText("difficulty"),
            fields.OptionalTimestamp("enteredAtServer"), fields.OptionalTimestamp("enteredAtUtc"))
            { Raid = fields.OptionalBoolean("raid") }, ExportedInstanceEntries.MaximumEntries);
        var normalized = new ExportedInstanceEntries(ExportedInstanceEntries.CurrentVersion, completeness, observedAt, entries ?? []);
        return normalized.IsValid() ? normalized : throw section.Invalid("entries", "must be a valid partial instance-entry log");
    }

    static ExportedWorldBuffs WorldBuffsSection(SavedVariablesFields section, SectionCompleteness completeness, DateTimeOffset? observedAt)
    {
        if (section.Int32("version") != ExportedWorldBuffs.CurrentVersion)
        {
            throw section.Shape("version", "is unsupported; update Forever Atlas", "supportedVersion", "unsupportedVersion");
        }

        // Spell ids outside the documented list are dropped rather than guessed at.
        var buffs = section.Array("buffs", fields => KnownWorldBuffs.ForSpell(fields.PositiveInt32("spellId"), fields.PositiveInt32("remainingSeconds")),
            ExportedWorldBuffs.MaximumBuffs);
        var normalized = new ExportedWorldBuffs(ExportedWorldBuffs.CurrentVersion, completeness, observedAt, [.. (buffs ?? []).OfType<ObservedWorldBuff>()]);
        return normalized.IsValid() ? normalized : throw section.Invalid("buffs", "must be a dated list of world buffs with a remaining duration");
    }

    static ExportedPlayedTime PlayedTime(SavedVariablesFields section, SectionCompleteness completeness, DateTimeOffset? observedAt)
    {
        if (section.Int32("version") != ExportedPlayedTime.CurrentVersion)
        {
            throw section.Shape("version", "is unsupported; update Forever Atlas", "supportedVersion", "unsupportedVersion");
        }

        section.Ignore("sequence");
        var snapshots = section.Array("snapshots", fields => new ObservedProgressSnapshot(
            fields.Text("recordId"),
            fields.Text("reason") switch
            {
                "login" => ProgressSnapshotReason.Login,
                "logout" => ProgressSnapshotReason.Logout,
                "levelUp" => ProgressSnapshotReason.LevelUp,
                "played" => ProgressSnapshotReason.Played,
                _ => throw fields.Invalid("reason", "must be login, logout, levelUp or played")
            },
            fields.Timestamp("at"), fields.OptionalInteger("sequence"), fields.OptionalInt32("level"),
            fields.OptionalInteger("xp"), fields.ObservedNonnegativeInteger("xpMax"), fields.ObservedNonnegativeInteger("restedXp"),
            fields.OptionalInteger("totalPlayedSeconds"), fields.OptionalInteger("levelPlayedSeconds"))
            {
                IsResting = fields.ObservedBoolean("isResting"),
                InitialLogin = fields.ObservedBoolean("initialLogin")
            }, ExportedPlayedTime.MaximumEntries);
        var normalized = new ExportedPlayedTime(ExportedPlayedTime.CurrentVersion, completeness, observedAt, snapshots ?? []);
        return normalized.IsValid() ? normalized : throw section.Invalid("snapshots", "must be a valid partial log of level and played-time snapshots");
    }

    static ExportedSpecSnapshot SpecSnapshot(SavedVariablesFields section, SectionCompleteness completeness, DateTimeOffset? observedAt)
    {
        var trees = section.IndexedRows("pointsByTree", (index, row) => new SpecTreePoints(
            index <= ExportedSpecSnapshot.MaximumTrees ? (int)index : throw row.Invalid("index", "is outside the tree range"),
            row.OptionalInt32("points")), ExportedSpecSnapshot.MaximumTrees);
        var snapshot = new ExportedSpecSnapshot(completeness, observedAt.GetValueOrDefault(), section.OptionalText("name"),
            trees ?? [], section.OptionalBoolean("unverified") is true);
        return snapshot.IsValid() ? snapshot : throw section.Invalid("pointsByTree", "must be a dated, unverified spec or talent point reading");
    }

    static GameRegion Region(string? value) => value switch
    {
        "US" or "EU" or "KR" or "TW" or "CN" or "OC" => value,
        _ => GameRegion.Unknown
    };

    static GameRuleset Ruleset(string? value) =>
        value is not null && GameRuleset.Known.Contains(value) ? new(value) : GameRuleset.Unknown;

    static ExportedSections NormalizeSections(SavedVariablesFields? fields, ExportedWatchedQuests? questList)
    {
        if (fields is null)
        {
            return new(WatchedQuests: questList);
        }

        fields.RequireEntryLimit(MaximumSectionsPerCharacter);
        var readings = fields.Section("watchedQuests", TrainerAndQuestFields.QuestReadings) ?? [];
        var watchedIds = questList?.Watches.Select(watch => watch.QuestId).ToHashSet();
        var sections = new ExportedSections(
            fields.Section("bags", (section, completeness, at) => Inventory(section, completeness, at, InventoryContainer.Bags)),
            fields.Section("bank", (section, completeness, at) => Inventory(section, completeness, at, InventoryContainer.Bank)),
            fields.Section("equipment", Equipment),
            fields.Section("professions", Professions),
            fields.Section("money", Currency),
            fields.Section("quests", Quests),
            fields.Section("reputation", Reputation),
            fields.Section("attunements", Attunements),
            fields.Section("mounts", Mounts),
            fields.Section("mail", Mail),
            fields.Section("auctions", Auctions),
            fields.Section("lockouts", Lockouts),
            fields.Section("auctionMail", AuctionMail),
            fields.Section("clientBuild", ClientBuild),
            fields.Section("talents", Talents),
            fields.Section("instanceEntries", InstanceEntries),
            fields.Section("recipes", RecipeBooks),
            fields.Section("foreverProgression", ForeverProgressionSavedVariables.Read),
            fields.Section("worldBuffs", WorldBuffsSection),
            fields.Section("playedTime", PlayedTime),
            fields.Section("outgoingMail", OutgoingMailFields.Read),
            fields.Section("currencies", CurrencyBalances),
            XpGains: fields.Section("xpGains", ExperienceFields.Read),
            Deaths: fields.Section("deaths", DeathFields.Read),
            Hearth: fields.Section("hearth", TravelFields.Hearth),
            FlightMaps: fields.Section("flightMaps", TravelFields.FlightMaps),
            RepairQuote: fields.Section("repairQuote", RepairQuote),
            AddonCost: fields.Section("addonCost", AddonCost),
            PvpProgress: fields.Section("pvpProgress", PvpProgressSavedVariables.Read),
            SpecSnapshot: fields.Section("specSnapshot", SpecSnapshot),
            TrainerVisits: fields.Section("trainerVisits", TrainerAndQuestFields.TrainerVisits),
            WatchedQuests: questList is null || watchedIds is null ? null : questList with
            {
                Rows = [.. readings.Where(row => watchedIds.Contains(row.QuestId))]
            },
            ObserverErrors: ReadObserverErrors(fields),
            OwnLoot: fields.Section("ownLoot", OwnLoot),
            QuestItemNeeds: fields.Section("questItemNeeds", QuestItemNeedFields.Read),
            GatheringNodes: fields.Section("gatheringNodes", GatheringNodeFields.Read),
            QuestRewardOffers: fields.Section("questRewardOffers", QuestRewardOfferFields.Read),
            RareSightings: fields.Section("rareSightings", RareSightingFields.Read),
            HunterPets: fields.Section("hunterPets", HunterPetFields.Read),
            DisenchantYields: fields.Section("disenchantYields", DisenchantYieldFields.Read),
            InstanceRecaps: fields.Section("instanceRecaps", InstanceRecapFields.Read),
            RecipeVendorSightings: fields.Section("recipeVendorSightings", ProfessionEvidenceFields.VendorSightings),
            ProfessionSkillLines: fields.Section("professionSkillLines", ProfessionEvidenceFields.SkillLines),
            GuildBank: fields.Section("guildBank", GuildBankFields.Read),
            Companions: fields.Section("companions", CollectionIds),
            Titles: fields.Section("titles", CollectionIds),
            Toys: fields.Section("toys", CollectionIds),
            ActiveBuffs: fields.Section("activeBuffs", BuffFields.Active),
            PersonalWorldBuffs: fields.Section("personalWorldBuffs", BuffFields.World),
            RealmClock: fields.Section("realmClock", RealmClockFields.Read));
        sections = sections with
        {
            AuctionPosts = fields.Section("auctionPosts", AuctionPosts),
            QuickNotes = fields.Section("quickNotes", QuickNoteFields.Read),
            OwnMailTransfers = fields.Section("ownMailTransfers", OwnMailTransferFields.Read),
            RepeatableQuests = fields.Section("repeatableQuests", RepeatableQuestFields.Read),
            RecipeBands = fields.Section("recipeBands", RecipeBandFields.Read),
            ItemSetProgress = ItemSetProgressFields.Read(fields),
            PlaySessions = PlaySessionLuaFields.Read(fields),
            WeaponSkillLines = fields.Section("weaponSkillLines", WeaponSkillFields.SkillLines)
        };
        fields.WarnAboutUnknownFields();
        return sections;
    }

    static ExportedObserverErrors? ReadObserverErrors(SavedVariablesFields fields)
    {
        try
        {
            return fields.Section("observerErrors", ObserverErrors);
        }
        catch (InvalidSavedVariablesException)
        {
            // An incompatible optional ledger must not prevent importing the character's observations.
            return null;
        }
    }

    static ExportedObserverErrors? ObserverErrors(SavedVariablesFields fields, SectionCompleteness completeness, DateTimeOffset? observedAt)
    {
        var version = fields.OptionalInt32("version");
        if (version != 1) return null;
        if (completeness != SectionCompleteness.Partial || observedAt is not { } at) return null;

        var parsed = fields.Array("rows", ObserverError, ExportedObserverErrors.MaximumRows);
        var rows = (parsed ?? []).OfType<ObserverFailure>().Where(row => row.IsValid(at))
            .DistinctBy(row => row.Observer, StringComparer.Ordinal).ToArray();
        return rows.Length == 0 ? null : new ExportedObserverErrors(1, at, rows);
    }

    static ObserverFailure? ObserverError(SavedVariablesFields row)
    {
        try
        {
            return new ObserverFailure(row.Text("observer"), row.Text("message"), row.Int32("count"), row.Timestamp("firstAt"),
                row.Timestamp("lastAt"), row.OptionalText("addonVersion"), row.OptionalText("clientBuild"));
        }
        catch (InvalidSavedVariablesException)
        {
            return null;
        }
    }

    static ExportedOwnLoot OwnLoot(SavedVariablesFields fields, SectionCompleteness completeness, DateTimeOffset? at)
    {
        var evidence = new ExportedOwnLoot(fields.Int32("version"), at ?? default,
            fields.Array("rows", row => new OwnLootReceipt(row.Int32("itemId"), row.Timestamp("at")), maxEntries: ExportedOwnLoot.MaximumRows) ?? []);
        return completeness == SectionCompleteness.Partial && evidence.IsValid() ? evidence
            : throw fields.Invalid("rows", "must contain bounded, dated own-loot receipts");
    }

    static ExportedRecipes? RecipeBooks(SavedVariablesFields fields, SectionCompleteness completeness, DateTimeOffset? observedAt)
    {
        var version = fields.OptionalInt32("version") ?? 1;
        if (version is not (1 or 2) || completeness == SectionCompleteness.Unknown)
        {
            return null;
        }

        var books = fields.Array("books", RecipeBook, ExportedRecipes.MaximumBooks) ?? [];
        var snapshot = new ExportedRecipes(version, completeness, books);
        return snapshot.IsValid() ? snapshot : throw fields.Invalid("books", "must contain valid dated partial recipe observations");
    }

    static ExportedRecipeBook RecipeBook(SavedVariablesFields fields) => new(
        fields.Text("professionKey"), fields.OptionalText("name"), fields.Timestamp("observedAt"),
        fields.OptionalInt32("rank"), fields.OptionalInt32("maxRank"),
        fields.Array("recipes", Recipe, ExportedRecipes.MaximumRecipes) ?? []);

    static ObservedRecipe Recipe(SavedVariablesFields fields) => new(
        fields.OptionalInt32("recipeId"), fields.OptionalText("name"), fields.OptionalInt32("outputItemId"),
        fields.OptionalInt32("minMade"), fields.OptionalInt32("maxMade"), fields.OptionalText("difficulty"),
        fields.Array("reagents", reagent => new ObservedReagent(reagent.OptionalInt32("itemId"), reagent.OptionalInt32("count"),
            reagent.OptionalText("name")), ExportedRecipes.MaximumReagents), fields.OptionalTimestamp("readyAt"));

    static ExportedTalents? Talents(SavedVariablesFields fields, SectionCompleteness completeness, DateTimeOffset? observedAt)
    {
        var tabs = fields.Array("tabs", TalentTab, ExportedTalents.MaximumTabs);
        // Earlier addons wrote rank indexes or a loadout ID only. Do not reinterpret these as named tabs.
        if (tabs is null)
        {
            return null;
        }

        var snapshot = new ExportedTalents(completeness, observedAt, tabs, fields.OptionalInt32("unspentPoints"));
        return snapshot.IsValid() ? snapshot : throw fields.Invalid("tabs", "requires a valid dated partial talent snapshot");
    }

    static ObservedTalentTab TalentTab(SavedVariablesFields fields) =>
        new(fields.Int32("index"), fields.OptionalText("name"), fields.OptionalInt32("pointsSpent"),
            fields.OptionalText("icon"), fields.OptionalText("background"),
            fields.Array("talents", Talent, ObservedTalentTab.MaximumTalents) ?? throw fields.Invalid("talents", "must be a table"));

    static ObservedTalent Talent(SavedVariablesFields fields) => new(fields.Int32("index"), fields.Text("name"),
        fields.Int32("tier"), fields.Int32("column"), fields.Int32("rank"), fields.Int32("maxRank"));

    static ExportedAuctionPosts AuctionPosts(SavedVariablesFields fields, SectionCompleteness completeness, DateTimeOffset? observedAt)
    {
        var posts = fields.Array("posts", AuctionPost, ExportedAuctionPosts.MaximumPosts) ?? [];
        var log = new ExportedAuctionPosts(completeness, observedAt, posts);
        return log.IsValid() ? log : throw fields.Invalid("posts", "must contain valid confirmed auction posts in a dated partial log");
    }

    static ObservedAuctionPost AuctionPost(SavedVariablesFields row) => new()
    {
        ItemId = row.PositiveInt32("itemId"),
        Quantity = row.PositiveInt32("quantity"),
        DurationHours = row.PositiveInt32("durationHours"),
        StartCopper = row.OptionalInteger("startCopper"),
        BuyoutCopper = row.OptionalInteger("buyoutCopper"),
        DepositCopper = row.OptionalInteger("depositCopper"),
        PostedAt = row.Timestamp("postedAt"),
        LowestAskCopper = row.OptionalInteger("lowestAskCopper")
    };

    static ExportedCollectionIds CollectionIds(SavedVariablesFields fields, SectionCompleteness completeness, DateTimeOffset? observedAt)
    {
        var snapshot = new ExportedCollectionIds(completeness, observedAt, fields.Integers("ids", ExportedCollectionIds.MaximumIds) ?? []);
        return snapshot.IsValid() ? snapshot : throw fields.Invalid("ids", "requires a dated partial snapshot with 1 to 512 distinct positive IDs");
    }

    static ExportedMountJournal Mounts(SavedVariablesFields fields, SectionCompleteness completeness, DateTimeOffset? observedAt)
    {
        var snapshot = new ExportedMountJournal(completeness, observedAt, fields.Integers("ownedMountJournalIds", ExportedMountJournal.MaximumIds) ?? []);
        return snapshot.IsPositiveSnapshot() ? snapshot : throw fields.Invalid("mounts", "requires a dated partial snapshot with 1 to 512 distinct positive journal IDs");
    }

    static ExportedInventory Inventory(
        SavedVariablesFields fields, SectionCompleteness completeness, DateTimeOffset? observedAt, InventoryContainer section)
    {
        var version = fields.OptionalInt32("version");
        var bagReadAt = section == InventoryContainer.Bags && completeness is (SectionCompleteness.Partial or SectionCompleteness.Complete) &&
            observedAt > DateTimeOffset.UnixEpoch ? observedAt : null;
        var items = fields.Array("items", item => InventoryStack(item, version, bagReadAt));
        var capacity = version == 2 ? StorageCapacityFields.Read(fields) : null;
        if (version == 2) fields.OptionalBoolean("vendorPricesUnverified");
        if ((observedAt is null || observedAt <= DateTimeOffset.UnixEpoch || completeness == SectionCompleteness.Unknown) && items?.Any(item => item.VendorSellCopper.HasValue) is true)
            throw fields.Invalid("items", "vendor prices require a dated bag or bank observation");
        var inventory = new ExportedInventory(completeness, observedAt, items, Capacity: capacity);
        return inventory.HasValidCapacity(section) ? inventory : throw fields.Invalid("capacity", "must contain valid dated container observations");
    }

    static ObservedItem InventoryStack(SavedVariablesFields item, int? version, DateTimeOffset? bagReadAt)
    {
        var stack = new ObservedItem(item.Int32("itemId"), item.Text("location"), item.PositiveInt32("quantity"),
            item.OptionalBoolean("suffixFree"), item.OptionalBoolean("bound"), version == 2 ? ReadVendorPrice(item) : null);
        if (bagReadAt is null || !stack.CanCarryBagBinding) return stack;

        // Bag evidence is optional, including kinds or window shapes introduced by newer addons.
        return (stack with { Binding = BagBindingFields.Kind(item), TradeWindow = BagBindingFields.TradeWindow(item, bagReadAt) })
            .WithBindingRestriction();
    }

    static long? ReadVendorPrice(SavedVariablesFields item)
    {
        var copper = item.OptionalInteger("vendorSellCopper");
        return copper is null or (>= 0 and <= ExportedRepairQuote.MaxClientCopper)
            ? copper : throw item.Invalid("vendorSellCopper", "must be a nonnegative safe integer");
    }

    static ExportedAddonCost AddonCost(SavedVariablesFields fields, SectionCompleteness completeness, DateTimeOffset? observedAt)
    {
        if (fields.Integer("version") != 1) throw fields.Invalid("version", "must be 1");
        if (completeness != SectionCompleteness.Partial) throw fields.Invalid("completeness", "must be partial");
        if (fields.OptionalBoolean("unverified") != true) throw fields.Invalid("unverified", "must be true");
        var reading = new ExportedAddonCost(observedAt ?? throw fields.Invalid("observedAt", "must date the cost reading"),
            fields.OptionalNumber("memoryKiB"), fields.OptionalNumber("cpuMilliseconds"), fields.OptionalInteger("savedVariablesEstimatedBytes"));
        return reading.IsValid() ? reading : throw fields.Invalid("addonCost", "must contain a dated reading within the supported metric ranges");
    }

    static ExportedRepairQuote? RepairQuote(SavedVariablesFields fields, SectionCompleteness completeness, DateTimeOffset? observedAt)
    {
        if (fields.OptionalInt32("version") != 1 || completeness == SectionCompleteness.Unknown) return null;
        fields.OptionalBoolean("unverified");
        var quote = new ExportedRepairQuote(observedAt ?? throw fields.Invalid("observedAt", "must date the repairer visit"), fields.Integer("copper"));
        return quote.IsValid() ? quote : throw fields.Invalid("copper", "must be a nonnegative safe integer on a dated repair quote");
    }

    // The addon reads at most 100 inbox rows and keeps at most 256 attachments, and marks anything it cut as partial.
    static ExportedInventory Mail(SavedVariablesFields fields, SectionCompleteness completeness, DateTimeOffset? observedAt)
    {
        var moneyComplete = fields.OptionalBoolean("attachedMoneyComplete");
        var inventory = new ExportedInventory(Completeness: completeness, ObservedAt: observedAt,
            Items: fields.Array("items", item => new ObservedItem(
                item.PositiveInt32("itemId"), item.Text("location"), item.PositiveInt32("quantity")), MaximumMailItems),
            // Older addons may write no mail rows. Missing means unknown, unlike a complete empty inbox.
            Mails: fields.Array("mails", mail => new ObservedMailExpiry(
                ExpiresAt: mail.OptionalTimestamp("expiresAt"), Attachments: mail.Int32("attachments"), MoneyCopper: mail.OptionalPositiveInteger("moneyCopper"),
                CashOnDelivery: mail.OptionalBoolean("cod") ?? false, CodCopper: mail.OptionalPositiveInteger("codCopper"),
                AttachedMoneyCopper: mail.OptionalInt32("attachedMoneyCopper")), MaximumMailRows),
            Inbox: moneyComplete is { } complete ? new(Completeness: complete ? completeness : SectionCompleteness.Partial,
                AttachedMoneyComplete: complete) : null);
        return inventory.HasValidInbox() ? inventory : throw fields.Invalid("mails", "must contain valid inbox observations");
    }

    // The addon lists at most 150 own auctions. A buyout or expiry it could not read stays null; zero is not accepted for either.
    static ExportedAuctions Auctions(SavedVariablesFields fields, SectionCompleteness completeness, DateTimeOffset? observedAt) =>
        new(completeness, observedAt, fields.Array("listings", listing => new ObservedAuctionListing(
            listing.PositiveInt32("itemId"), listing.PositiveInt32("quantity"), listing.OptionalPositiveInteger("auctionId"),
            listing.OptionalPositiveInteger("buyoutCopper"), listing.OptionalTimestamp("expiresAt")), MaximumAuctionListings));

    // The addon reads at most 100 saved instances. It writes resetsAt as an absolute time only when the client gave seconds remaining.
    static ExportedLockouts Lockouts(SavedVariablesFields fields, SectionCompleteness completeness, DateTimeOffset? observedAt) =>
        new(completeness, observedAt, fields.Array("instances", instance => new ObservedLockout(
            instance.Text("name"), instance.OptionalInt32("difficultyId"), instance.OptionalText("difficulty"),
            instance.OptionalBoolean("locked") ?? throw instance.Invalid("locked", "must be a boolean"),
            instance.OptionalBoolean("extended"), instance.OptionalBoolean("raid"), instance.OptionalTimestamp("resetsAt")), MaximumLockouts));

    static ExportedAuctionMail? AuctionMail(SavedVariablesFields fields, SectionCompleteness completeness, DateTimeOffset? observedAt)
    {
        var version = fields.OptionalInt32("version") ?? 1;
        if (version is not (1 or ExportedAuctionMail.CurrentVersion)) return null;

        var invoices = fields.Array("records", AuctionInvoice, ExportedAuctionMail.MaximumRecords);
        var returns = version == ExportedAuctionMail.CurrentVersion
            ? fields.Array("returns", AuctionReturn, ExportedAuctionMail.MaximumRecords - (invoices?.Length ?? 0))
            : null;
        return new(completeness, observedAt, invoices) { Version = version, Returns = returns };
    }

    static ObservedAuctionMailRecord AuctionInvoice(SavedVariablesFields record)
    {
        var observed = new ObservedAuctionMailRecord(
            record.Text("id"),
            record.Text("kind") switch
            {
                "sale" => AuctionMailKind.Sale,
                "purchase" => AuctionMailKind.Purchase,
                _ => throw record.Invalid("kind", "must be sale or purchase")
            },
            record.OptionalBoolean("pending") ?? false,
            record.OptionalText("itemName"),
            record.OptionalInt32("itemId"),
            record.OptionalInt32("quantity"),
            record.Integer("bidCopper"),
            record.OptionalInteger("buyoutCopper"),
            record.OptionalInteger("depositCopper"),
            record.OptionalInteger("feeCopper"),
            record.Timestamp("firstSeenAt"),
            record.OptionalTimestamp("expiresAt"));
        return observed.IsValid()
            ? observed
            : throw record.Invalid("id", "is not a valid auction invoice: a sale needs a positive price, a deposit and a cut that leave positive proceeds; a purchase needs a positive price only");
    }

    static ObservedAuctionReturn AuctionReturn(SavedVariablesFields record)
    {
        var observed = new ObservedAuctionReturn(
            record.Text("id"),
            record.Text("kind") switch
            {
                "expired" => AuctionMailKind.Expired,
                "cancelled" => AuctionMailKind.Cancelled,
                _ => throw record.Invalid("kind", "must be expired or cancelled")
            },
            record.OptionalText("itemName"), record.OptionalInt32("itemId"),
            record.Timestamp("firstSeenAt"), record.Timestamp("expiresAt"), record.OptionalInt32("quantity"));
        return observed.IsValid() ? observed : throw record.Invalid("id", "is not a valid auction return");
    }

    static ExportedEquipment Equipment(SavedVariablesFields fields, SectionCompleteness completeness, DateTimeOffset? observedAt)
    {
        fields.OptionalBoolean("durabilityUnverified");
        var section = new ExportedEquipment(completeness, observedAt, fields.Array("slots", EquipmentSlot),
            fields.Integers("emptySlots", ExportedEquipment.MaximumObservedSlots));
        return section.HasValidEmptySlots()
            ? section
            : throw fields.Invalid("emptySlots", "must contain distinct slot numbers from 0 to 30 that are not in slots");
    }

    static EquippedItem EquipmentSlot(SavedVariablesFields fields)
    {
        var item = new EquippedItem(fields.Int32("slot"), fields.Int32("itemId"),
            fields.OptionalInt32("durabilityCurrent"), fields.OptionalInt32("durabilityMaximum"),
            fields.OptionalInt32("enchantId"), fields.OptionalInt32("itemLevel"), fields.OptionalBoolean("suffixFree"));
        return item.HasValidAuditFields()
            ? item
            : throw fields.Invalid("slot", "has invalid durability, enchant ID or item level");
    }

    static ExportedProfessions Professions(SavedVariablesFields fields, SectionCompleteness completeness, DateTimeOffset? observedAt) =>
        new(completeness, observedAt, fields.Array("skills", skill => new ObservedProfession(
            skill.Text("professionKey"), skill.Int32("skill"), skill.OptionalInt32("maxSkill"), [])));

    static ExportedQuests Quests(SavedVariablesFields fields, SectionCompleteness completeness, DateTimeOffset? observedAt)
    {
        var completed = fields.Integers("completed");
        var active = fields.Integers("active");
        if (active is null && completeness == SectionCompleteness.Partial)
        {
            active = fields.Array("quests", quest =>
            {
                // Legacy rows came from the active log; the flag was readiness, not completion history.
                quest.Ignore("complete");
                return quest.PositiveInt32("questId");
            });
        }

        return new(completeness, observedAt, completed, active,
            fields.Array("activeNames", quest => new ObservedQuestName(quest.PositiveInt32("questId"), ObservedText(quest, "name", 256)), 200),
            fields.OptionalTimestamp("activeObservedAt"), fields.OptionalTimestamp("completedObservedAt"));
    }

    static ExportedReputation Reputation(SavedVariablesFields fields, SectionCompleteness completeness, DateTimeOffset? observedAt) =>
        new(completeness, observedAt, fields.Array("factions", faction => new ObservedFaction(
            faction.Int32("factionId"), Standing(faction.OptionalInt32("standing")), faction.OptionalInt32("value"), faction.OptionalInt32("max"))),
            fields.Array("standings", FactionStanding, 200));

    static ObservedFactionStanding FactionStanding(SavedVariablesFields fields)
    {
        var name = ObservedText(fields, "name", 128);
        var id = fields.OptionalInt32("factionId");
        if (id is < 0)
        {
            throw fields.Invalid("factionId", "must be nonnegative");
        }
        if (name is null && id is null)
        {
            throw fields.Invalid("factionId", "is required when the name is missing");
        }
        return new(name, fields.OptionalInt32("standingId"), fields.OptionalInt32("barMin"), fields.OptionalInt32("barMax"),
            fields.OptionalInt32("barValue"), fields.OptionalBoolean("isHeader"), id);
    }

    static ExportedClientBuild ClientBuild(SavedVariablesFields fields, SectionCompleteness completeness, DateTimeOffset? observedAt)
    {
        var tocVersion = fields.OptionalInt32("tocVersion");
        if (tocVersion is <= 0)
        {
            throw fields.Invalid("tocVersion", "must be a positive integer when present");
        }
        var projectId = fields.OptionalInt32("projectId");
        if (projectId is <= 0)
        {
            throw fields.Invalid("projectId", "must be a positive integer when present");
        }
        var activeSeasonId = fields.OptionalInt32("activeSeasonId");
        if (activeSeasonId is < 0)
        {
            throw fields.Invalid("activeSeasonId", "must be a nonnegative integer when present");
        }
        return new(completeness, observedAt, ObservedText(fields, "version", 32), ObservedText(fields, "build", 32),
            ObservedText(fields, "date", 32), tocVersion, ObservedText(fields, "realm", 128), fields.OptionalBoolean("hardcoreActive"),
            ObservedText(fields, "normalizedRealm", 128), ObservedText(fields, "portal", 32), projectId,
            fields.OptionalBoolean("seasonActive"), activeSeasonId);
    }

    static string? ObservedText(SavedVariablesFields fields, string field, int maximum)
    {
        var value = fields.OptionalText(field);
        if (value is null)
        {
            return null;
        }
        if (value.Length > maximum || string.IsNullOrWhiteSpace(value))
        {
            throw fields.Invalid(field, $"must be a nonempty string of at most {maximum} characters when present");
        }
        return value;
    }

    static ExportedAttunements Attunements(SavedVariablesFields fields, SectionCompleteness completeness, DateTimeOffset? observedAt) =>
        new(completeness, observedAt, fields.Array("attunements", attunement => new ObservedAttunement(
            attunement.Text("key"), attunement.OptionalText("state") switch
            {
                "complete" => AttunementState.Complete,
                "inProgress" => AttunementState.InProgress,
                _ => AttunementState.Unknown
            })));

    // A standing the addon could not read, or one outside the game's 1 to 8 range, stays unknown.
    static ReputationStanding Standing(int? value) => value is >= 1 and <= 8 ? (ReputationStanding)value.Value : ReputationStanding.Unknown;

    static ExportedCurrencyBalances CurrencyBalances(SavedVariablesFields fields, SectionCompleteness completeness, DateTimeOffset? observedAt)
    {
        var rows = fields.Array("currencies", row => new ObservedCurrencyBalance(row.PositiveInt32("currencyId"),
            row.OptionalText("name"), row.Integer("quantity"), row.OptionalInteger("maxQuantity")), ExportedCurrencyBalances.MaximumBalances);
        var balances = new ExportedCurrencyBalances(completeness, observedAt, rows ?? []);
        return balances.IsValid() ? balances : throw fields.Invalid("currencies", "must contain distinct observed balances with nonnegative amounts");
    }

    static ExportedCurrency Currency(SavedVariablesFields fields, SectionCompleteness completeness, DateTimeOffset? observedAt)
    {
        var copper = fields.OptionalInteger("copper");
        if (copper < 0 || (completeness == SectionCompleteness.Complete ? copper is null : copper == 0))
        {
            throw fields.Invalid("copper", "must be nonnegative, and requires a complete observation to be zero");
        }

        return new(completeness, observedAt, copper.HasValue ? new Copper(copper.Value) : null);
    }
}

sealed class InvalidSavedVariablesException(string message, LayoutDifference? difference = null) : Exception(message)
{
    internal LayoutDifference? Difference { get; } = difference;
}
