using ForeverAtlas.Agenda.PlaySessions.Observing;
using ForeverAtlas.Characters.WeaponSkills.Observing;
using ForeverAtlas.Progression.Gear.ItemSets.Observing;
using ForeverAtlas.Market.Providers.Fixture;
using ForeverAtlas.Agenda.Repeatables.Observing;
using ForeverAtlas.Agenda.Resets;
using ForeverAtlas.Progression.Leveling.PlayedTime;
using ForeverAtlas.Progression.Quests.Watching;
using ForeverAtlas.Progression.Training.Visits;
using ForeverAtlas.Professions.Specializations.Demo;
using static ForeverAtlas.Accounts.Import.DemoAccountFixture;
using static ForeverAtlas.Professions.Catalog.SyntheticCatalog;

namespace ForeverAtlas.Accounts.Import.Demo;

/// <summary>Extra observations for the demo load command only. IDs and values added here are sample data.</summary>
internal static class DemoObservations
{
    internal const string Instance = "Fixture Sunken Hall";
    internal const string WandName = "Sample driftwood wand";
    internal const int HealingDraught = 9951005;
    internal const int HealingTonic = 9951006;
    internal const string HealingDraughtName = "Sample healing draught";
    internal const string HealingTonicName = "Sample healing tonic";
    const int SampleBuckle = 9951004;
    const int SampleGroupLoot = 9951005;
    const int SampleToken = 9952001;
    const string Realm = "Sample Observatory";

    internal static AccountExport AddTo(AccountExport export)
    {
        var now = export.ExportedAt;
        return export with
        {
            Characters = export.Characters.Select(character => Extend(character, now)).ToArray(),
            Items =
            [
                new(Vest, now.AddHours(-2), "Demo cloth vest", RequiredLevel: 10, EquipSlot: "INVTYPE_CHEST",
                    Stats: [new("ITEM_MOD_STAMINA_SHORT", 2)]),
                new(Robe, now.AddHours(-5), "Demo quilted robe", RequiredLevel: 20, EquipSlot: "INVTYPE_ROBE",
                    Stats: [new("ITEM_MOD_STAMINA_SHORT", 5)]),
                new(Wand, now.AddHours(-2), WandName, EquipSlot: "INVTYPE_RANGEDRIGHT"),
                new(SampleBuckle, now.AddHours(-2), "Sample cracked buckle", Quality: 0, VendorSellCopper: 7),
                new(SilkCloth, now.AddHours(-2), "Silk Cloth"),
                new(BoltOfMageweave, now.AddHours(-2), "Bolt of Mageweave", StackSize: 10),
                new(HealingDraught, now.AddHours(-2), HealingDraughtName),
                new(HealingTonic, now.AddHours(-2), HealingTonicName),
                new(SampleGroupLoot, now.AddMinutes(-10), "Sample group loot cloak")
            ],
            WorldBuffTimers = new([new("sample-buff-drop", KnownWorldBuffs.Songflower, "picked", now.AddMinutes(-40), Realm, "Horde")])
        };
    }

    static ExportedCharacter Extend(ExportedCharacter character, DateTimeOffset now)
    {
        if (character.SourceCharacterKey.Value is not (Aster or Ember)) return character;
        var sections = character.SourceCharacterKey.Value == Aster ? Tailor(character, now) : Courier(character);
        return character with
        {
            Faction = "Horde",
            Region = FixtureMarketProvider.Region,
            Ruleset = FixtureMarketProvider.Ruleset,
            Sections = sections with
            {
                ClientBuild = new(SectionCompleteness.Partial, character.ObservedAt, null, "sample-build-01", null, null, Realm, null),
                RealmClock = new(character.ObservedAt, Realm, (character.ObservedAt.UtcDateTime.Hour * 60 + character.ObservedAt.Minute + 120) % 1440),
                WeaponSkillLines = character.SourceCharacterKey.Value == Ember ? new(ExportedWeaponSkillLines.CurrentVersion, SectionCompleteness.Partial,
                    character.ObservedAt, [new("Sample daggers", "Sample weapon skills", 92, 110), new("Sample defense", "Sample class skills", 84, 110)]) : null,
                ItemSetProgress = character.SourceCharacterKey.Value == Aster ? new(ExportedItemSetProgress.CurrentVersion,
                    SectionCompleteness.Partial, character.ObservedAt,
                    [new("Sample expedition set", 1, 2, character.ObservedAt, ["Demo cloth vest", "Sample expedition hood"],
                        ["(2) Set: Sample bonus text."], [new(Vest, "Demo cloth vest", 5, "INVTYPE_CHEST")])]) : null,
                PlaySessions = SamplePlaySessions(character.SourceCharacterKey.Value == Aster, now),
                WatchedQuests = SampleWatches(character, now),
                RepeatableQuests = SampleRepeatables(character, now),
                // These synthetic ranks exercise the editor; they make no claim about any real talent tree.
                Talents = character.SourceCharacterKey.Value == Aster ? new(SectionCompleteness.Partial, character.ObservedAt,
                    [new(1, "Demo tree", 3, null, null, [new(1, "Demo talent A", 1, 1, 3, 5), new(2, "Demo talent B", 1, 2, 0, 5)])], 23) : null
            }
        };
    }

    static ExportedRepeatableQuests SampleRepeatables(ExportedCharacter character, DateTimeOffset now) => new(
        ExportedRepeatableQuests.CurrentVersion, now,
        [
            new(9910041, "Sample observatory rounds", ResetCadence.Daily, false, false, true, null,
                character.SourceCharacterKey.Value == Aster ? now : null, 12_500, null),
            new(9910042, "Sample archives report", ResetCadence.Weekly, true, true, false,
                character.SourceCharacterKey.Value == Ember, null, null, 250)
        ]);

    static ExportedWatchedQuests SampleWatches(ExportedCharacter character, DateTimeOffset now) => new(
        ExportedWatchedQuests.CurrentVersion, SectionCompleteness.Partial, now.AddDays(-1), 1,
        [new(9910006, "Sample archive fragments", "Sample vault key"), new(9910010, "Sample vault key", "Sample vault key")],
        character.SourceCharacterKey.Value == Aster
            ? [new(9910006, character.ObservedAt, "Sample Reach: Archive Fragments", true, true, false), new(9910010, character.ObservedAt, null, null, null, null)]
            : [new(9910006, character.ObservedAt, null, false, false, true)]);

    static ExportedPlaySessions SamplePlaySessions(bool aster, DateTimeOffset now)
    {
        var end = now.AddMinutes(aster ? -15 : -2);
        var start = end.AddMinutes(aster ? -32 : -12);
        PlaySessionReceipt receipt = aster
            ? new("sample-play-aster", start, end, 21_500, 1_200, 0, 18, -5, 0,
                new(start.AddMinutes(1), end.AddMinutes(-1), 1_800), [new(9920001, "Sample faction", 250, 1)])
            : new("sample-play-ember", start, end, -3_200, null, null, -6, null, 0, null, null);
        return new(ExportedPlaySessions.CurrentVersion, SectionCompleteness.Partial, end, [receipt]);
    }

    static ExportedSections Tailor(ExportedCharacter character, DateTimeOffset now)
    {
        var at = character.ObservedAt;
        return character.Sections with
        {
            Bags = new(SectionCompleteness.Complete, now.AddMinutes(-10),
            [
                new(SilkCloth, "bag:0:1", 20, SuffixFree: true, Bound: false), new(MageweaveCloth, "bag:0:2", 20, Bound: false),
                new(BoltOfMageweave, "bag:0:3", 4, Bound: false), new(SilkenThread, "bag:0:4", 6),
                new(BlackMageweaveVest, "bag:0:5", 1, Bound: false), new(SampleBuckle, "bag:0:6", 3, Bound: false),
                new(HealingDraught, "bag:0:7", 3), new(HealingTonic, "bag:0:8", 2),
                new(SampleGroupLoot, "bag:0:9", 1, Bound: true, Binding: ItemBinding.Soulbound,
                    TradeWindow: new(5_400, now.AddMinutes(-10)))
            ], Capacity: new(Complete: true, Containers:
                [new(Id: 0, Slots: 16, FreeSlots: 7, BagItemId: null, BagSubclass: null, BagFamily: 0),
                 new(Id: 1, Slots: 12, FreeSlots: 12, BagItemId: null, BagSubclass: null, BagFamily: 32), .. NoBagsEquipped(2, 3)])),
            Bank = new(SectionCompleteness.Complete, at, [new(SilkCloth, "bank:-1:1", 10)],
                Capacity: new(true, [new(StorageCapacityObservation.MainBankId, 24, 23, null, null), .. NoBagsEquipped(5, 7)])),
            Equipment = new(SectionCompleteness.Partial, at, [new(1, 1234), new(5, Vest, 21, 40, ItemLevel: 16, SuffixFree: true)], [17]),
            Professions = new(SectionCompleteness.Complete, at,
            [
                new(Tailoring, 225, 300, [BoltOfSilkRecipe, BoltOfMageweaveRecipe, BlackMageweaveVestRecipe]),
                new(Alchemy, 240, 300, [TransmuteGoldRecipe]), new("cooking", 75, 75, [])
            ]),
            CurrencyBalances = new(SectionCompleteness.Partial, at.AddMinutes(-10), [new(SampleToken, "Sample Token", 24, 100)]),
            Mail = new(Completeness: SectionCompleteness.Partial, ObservedAt: at, Items: [new(SilkCloth, "mail:1:1", 5)],
                Mails: [new(ExpiresAt: now.AddHours(10), Attachments: 1, MoneyCopper: null, CashOnDelivery: false, CodCopper: null, AttachedMoneyCopper: 0),
                        new(ExpiresAt: now.AddHours(16), Attachments: 0, MoneyCopper: 42_500, CashOnDelivery: false, CodCopper: null, AttachedMoneyCopper: 42_500)],
                Inbox: new(AttachedMoneyComplete: true)),
            Auctions = new(SectionCompleteness.Partial, at, [new(BlackMageweaveVest, 1, 9952011, 36_000, now.AddHours(12))]),
            AuctionMail = DemoAuctionHistory.ReturnMail(now, at),
            Lockouts = new(SectionCompleteness.Complete, at, [new(Instance, null, null, true, false, false, now.AddHours(30))]),
            InstanceEntries = new(ExportedInstanceEntries.CurrentVersion, SectionCompleteness.Partial, now.AddMinutes(-4),
                [new("sample-instance-1", Instance, null, null, null, null, now.AddMinutes(-32))]),
            TrainerVisits = new(ExportedTrainerVisits.CurrentVersion, SectionCompleteness.Partial, at,
                [new("Sample sewing trainer", at, 4, [DemoSpecializations.TrainerListing, DemoSpecializations.SpecializationListing,
                    new("Sample festival lining", "Rank 1", "unavailable", 30, 1200), new("Sample hem", null, "known", 10, 100)])]),
            Quests = new(SectionCompleteness.Partial, at, [9910001, 9910002, 9910005], [9910003, 9910006, 9910010],
                [new(9910006, "Reach: Archive Fragments"), new(9910010, "Vault: A Key in Three Parts")]),
            QuestItemNeeds = new(1, at, [new(9910006, "Reach: Archive Fragments", 1, "Sample fragments: 3/3", null, 3, 3, true)]),
            Reputation = new(SectionCompleteness.Partial, at, [new(9920001, ReputationStanding.Friendly, 2100, 6000)]),
            Attunements = new(SectionCompleteness.Partial, at, [new("fixture-vault-key", AttunementState.InProgress)]),
            Mounts = new(SectionCompleteness.Partial, at, [990001]), // Sample glider, FixtureCollectibleCatalog.
            PlayedTime = character.Level is { } level ? DemoPlayedTime.RestedBank("demo-aster-progress", level, at) : null,
            WorldBuffs = new(ExportedWorldBuffs.CurrentVersion, SectionCompleteness.Partial, at,
                [new(null, KnownWorldBuffs.Songflower, "Sample songflower aura", 9_000)])
        };
    }

    static IEnumerable<StorageContainerSlots> NoBagsEquipped(int firstId, int count) =>
        Enumerable.Range(firstId, count).Select(id => new StorageContainerSlots(id, 0, 0, null, null));

    static ExportedSections Courier(ExportedCharacter character)
    {
        var at = character.ObservedAt;
        return character.Sections with
        {
            Bags = new(SectionCompleteness.Complete, at,
            [
                new(Robe, "bag:0:1", 1, SuffixFree: true, Bound: false),
                new(SilkCloth, "bag:0:2", 18, Bound: false), new(SilkCloth, "bag:0:3", 4, Bound: true),
                new(SilkCloth, "bag:0:4", 3), new(MageweaveCloth, "bag:0:5", 20, Bound: false),
                new(BoltOfMageweave, "bag:0:6", 1, Bound: false)
            ]),
            CurrencyBalances = new(SectionCompleteness.Complete, at, [new(SampleToken, "Sample Token", 0, 100)]),
            TrainerVisits = new(ExportedTrainerVisits.CurrentVersion, SectionCompleteness.Partial, at,
                [new("Sample weapons trainer", at, 1, [new("Sample axes", null, "available", 10, 700)])]),
            OutgoingMail = new(ExportedOutgoingMail.CurrentVersion, SectionCompleteness.Partial, at,
            [
                new()
                {
                    RecordId = "sample-mail-1", RecipientName = "Demo Aster", RecipientRealm = Realm,
                    SentAt = at.AddMinutes(-15), MoneyCopper = 0, CodCopper = 0, Items = [new(SilkCloth, 8)]
                }
            ]),
            WorldBuffs = new(ExportedWorldBuffs.CurrentVersion, SectionCompleteness.Partial, at,
                [new(null, KnownWorldBuffs.Songflower, "Sample songflower aura", 1200)])
        };
    }
}
