using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Localization;

namespace ForeverAtlas.Progression.Catalog;

/// <summary>
/// SYNTHETIC FIXTURE CATALOG. Every row here is invented for development and the demo workspace: names, ids (99xxxxx),
/// stats, chances, costs and durations are not facts about any game build and are not copied from any guide or database.
/// It stands in for the versioned catalog store until permitted factual data can be imported. Item 1234 exists only
/// because the demo account fixture equips it.
/// </summary>
public static class FixtureCatalog
{
    public const string FixtureWeightSetPrefix = "fixture:";

    public static readonly GameBuild Build = "fixture-0";

    public static readonly CatalogVersion Version = new(
        "fixture-2026.1", Build, true,
        "Synthetic fixture catalog. Nothing in it describes the real game; replace it with permitted factual data per build.");

    static readonly CatalogProvenance _fixture = new(
        "Forever Atlas synthetic fixture", new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero), Build, "Synthetic - not game data", true);

    /// <summary>
    /// Stat keys a weight set may use. Imported profiles are data restricted to these keys.
    /// </summary>
    public static readonly IReadOnlyList<StatKey> Stats =
    [
        "stamina", "intellect", "spirit", "strength", "agility", "spellPower", "healingPower", "attackPower", "armor", "defense"
    ];

    /// <summary>
    /// Mechanics the score does not model. They are listed with every comparison instead of being guessed.
    /// </summary>
    public static readonly IReadOnlyList<EvidenceNote> NotModeledNotes =
    [
        new("gear.not-modeled.set-bonuses", "Set bonuses", []),
        new("gear.not-modeled.enchants-gems", "Enchants and gems", []),
        new("gear.not-modeled.talents", "Talents that change stat value", []),
        new("gear.not-modeled.hit-resistance-caps", "Hit and resistance caps (not verified for this build)", []),
        new("gear.not-modeled.weapon-skill", "Weapon skill and proficiency", []),
        new("gear.not-modeled.conditional-effects", "Conditional and on-use effects", []),
        new("gear.not-modeled.simulated-output", "Simulated damage or healing output", [])
    ];

    public static readonly IReadOnlyList<string> NotModeled = [.. NotModeledNotes.Select(note => note.Text)];

    public static readonly IReadOnlyList<WeightSetDefinition> WeightSets =
    [
        new("fixture:caster-v1", "Fixture caster weights", GearRole.Caster, 1,
            [new("spellPower", 1m), new("intellect", 0.6m), new("spirit", 0.2m), new("stamina", 0.1m)], "Fixture example, not a recommendation", _fixture),
        new("fixture:healer-v1", "Fixture healer weights", GearRole.Healer, 1,
            [new("healingPower", 1m), new("spellPower", 0.5m), new("intellect", 0.7m), new("spirit", 0.6m), new("stamina", 0.1m)], "Fixture example, not a recommendation", _fixture),
        new("fixture:melee-v1", "Fixture melee weights", GearRole.Melee, 1,
            [new("attackPower", 0.5m), new("agility", 1m), new("strength", 0.9m), new("stamina", 0.1m)], "Fixture example, not a recommendation", _fixture),
        new("fixture:tank-v1", "Fixture tank weights", GearRole.Tank, 1,
            [new("stamina", 1m), new("armor", 0.05m), new("defense", 0.8m), new("strength", 0.3m), new("agility", 0.3m)], "Fixture example, not a recommendation", _fixture)
    ];

    public static readonly IReadOnlyList<CatalogItem> Items =
    [
        new(1234, "Fixture Apprentice Circlet", GearSlotType.Head, [new("intellect", 4), new("stamina", 3)], _fixture, RequiredLevel: 20, Bind: BindRule.BindOnEquip),
        new(9900001, "Fixture Emberthread Cowl", GearSlotType.Head, [new("intellect", 9), new("stamina", 6), new("spellPower", 7)], _fixture, RequiredLevel: 32, Bind: BindRule.BindOnEquip),
        new(9900002, "Fixture Warden's Greathelm", GearSlotType.Head, [new("stamina", 12), new("strength", 8), new("armor", 120)], _fixture, RequiredLevel: 34, Classes: ["Warrior", "Paladin"], Bind: BindRule.BindOnPickup),
        new(9900003, "Fixture Tidecaller Hood", GearSlotType.Head, [new("intellect", 11), new("spirit", 9), new("healingPower", 12)], _fixture, RequiredLevel: 38, Bind: BindRule.BindOnPickup),
        new(9900004, "Fixture Signet of the Ledger", GearSlotType.Finger, [new("intellect", 5), new("spellPower", 6)], _fixture, RequiredLevel: 30, UniqueEquipped: true, Bind: BindRule.BindOnPickup),
        new(9900005, "Fixture Band of Unknown Origin", GearSlotType.Finger, [new("stamina", 5), new("agility", 5)], _fixture),
        new(9900006, "Fixture Robe of the Archive", GearSlotType.Chest, [new("intellect", 12), new("stamina", 8), new("spellPower", 10)], _fixture, RequiredLevel: 35, SetKey: "fixture-archive", Bind: BindRule.BindOnPickup),
        new(9900007, "Fixture Stitched Jerkin", GearSlotType.Chest, [new("agility", 10), new("stamina", 7), new("attackPower", 14)], _fixture, RequiredLevel: 20, Bind: BindRule.BindOnEquip),
        new(9900008, "Fixture Staff of Measures", GearSlotType.TwoHand, [new("intellect", 14), new("spirit", 8), new("spellPower", 12)], _fixture, RequiredLevel: 33, WeaponType: "Staff", Bind: BindRule.BindOnPickup),
        new(9900009, "Fixture Cutpurse Blade", GearSlotType.MainHand, [new("agility", 7), new("attackPower", 10)], _fixture, RequiredLevel: 15, WeaponType: "Dagger", Bind: BindRule.BindOnPickup),
        new(9900010, "Fixture Cloak of Margins", GearSlotType.Back, [new("stamina", 4), new("armor", 30)], _fixture, RequiredLevel: 15, Bind: BindRule.BindOnEquip)
    ];

    public static readonly IReadOnlyList<AcquisitionSource> Sources =
    [
        new("recipe:9900001", 9900001, AcquisitionKind.Recipe, "Crafted by tailoring", EvidenceLabel.Fixture, _fixture, Profession: "tailoring", RequiredSkill: 215),
        new("auction:9900001", 9900001, AcquisitionKind.Auction, "Tradeable; may be listed on the auction house", EvidenceLabel.Fixture, _fixture),
        new("drop:9900002", 9900002, AcquisitionKind.Drop, "Drops from the last boss of the Fixture Sunken Hall", EvidenceLabel.Fixture, _fixture,
            Content: "fx-sunken-hall", DropChance: 0.12m, SampleCount: 240, MinutesLow: 35, MinutesHigh: 55),
        new("quest:9900003", 9900003, AcquisitionKind.Quest, "Reward of the quest 'Reach: Tides of Record'", EvidenceLabel.Fixture, _fixture, Quest: 9910014),
        new("reputation:9900004", 9900004, AcquisitionKind.ReputationVendor, "Sold by the Fixture Archivists quartermaster", EvidenceLabel.Fixture, _fixture,
            VendorCost: 40000L, Faction: 9920001, RequiredStanding: ReputationStanding.Honored),
        new("drop:9900006", 9900006, AcquisitionKind.Drop, "Drops in the Fixture Vault; chance not measured", EvidenceLabel.Unknown, _fixture, Content: "fx-vault"),
        new("vendor:9900007", 9900007, AcquisitionKind.Vendor, "Sold by a leatherworking supplier", EvidenceLabel.Fixture, _fixture, VendorCost: 15000L),
        new("drop:9900008", 9900008, AcquisitionKind.Drop, "Drops from the second boss of the Fixture Sunken Hall", EvidenceLabel.Fixture, _fixture,
            Content: "fx-sunken-hall", DropChance: 0.08m, SampleCount: 35, MinutesLow: 35, MinutesHigh: 55),
        new("quest:9900009", 9900009, AcquisitionKind.Quest, "Reward of the quest 'Marches: Contested Bridge'", EvidenceLabel.Fixture, _fixture, Quest: 9910004),
        new("auction:9900010", 9900010, AcquisitionKind.Auction, "Tradeable; may be listed on the auction house", EvidenceLabel.Fixture, _fixture)
    ];

    public static readonly IReadOnlyList<ContentEntry> Content =
    [
        new("fx-sunken-hall", "Fixture Sunken Hall", ContentType.Dungeon, _fixture, MinLevel: 22, Reset: ResetRule.None,
            Bosses: ["Fixture Hall Steward", "Fixture Tide Scribe", "Fixture Drowned Warden"]),
        new("fx-vault", "Fixture Vault", ContentType.Raid, _fixture, MinLevel: 34, Attunement: "fixture-vault-key", Reset: ResetRule.Weekly,
            Bosses: ["Fixture Vault Clerk", "Fixture Twin Auditors", "Fixture Frozen Ledger", "Fixture Archivist Prime"])
    ];

    public static readonly IReadOnlyList<PrepTemplateItem> PrepTemplates =
    [
        new("hall:quests", "fx-sunken-hall", PrepCategory.Other, "Pick up the dungeon quests before entering", true, _fixture),
        new("vault:attunement", "fx-vault", PrepCategory.Attunement, "Vault key attunement complete", true, _fixture),
        new("vault:weapon-enchant", "fx-vault", PrepCategory.Enchant, "Weapon enchant applied", true, _fixture),
        new("vault:mana", "fx-vault", PrepCategory.Consumable, "Mana restoratives for long encounters", true, _fixture, "Quantity is your call; no amount is recommended."),
        new("vault:frost-resistance", "fx-vault", PrepCategory.Resistance, "Frost resistance gear for the Fixture Frozen Ledger", false, _fixture,
            "The encounter's mechanic is not verified for this build, so this is not a requirement.")
    ];

    public static readonly IReadOnlyList<AttunementDefinition> Attunements =
    [
        new("fixture-vault-key", "Fixture Vault key", "fx-vault", [9910010, 9910011, 9910012], _fixture)
    ];

    public static readonly IReadOnlyList<FactionEntry> Factions =
    [
        new(9920001, "Fixture Archivists", _fixture),
        new(9920002, "Fixture Wardens", _fixture)
    ];

    /// <summary>
    /// Reputation points needed to pass through a standing. Fixture values; unknown standings have no entry.
    /// </summary>
    public static readonly IReadOnlyDictionary<ReputationStanding, int> StandingSpans = new Dictionary<ReputationStanding, int>
    {
        [ReputationStanding.Neutral] = 3000,
        [ReputationStanding.Friendly] = 6000,
        [ReputationStanding.Honored] = 12000,
        [ReputationStanding.Revered] = 21000
    };

    public static readonly IReadOnlyList<ReputationSource> ReputationSources =
    [
        new("archivists:fragments", 9920001, "Turn in archive fragments", true, EvidenceLabel.Fixture, _fixture,
            ReputationPerCompletion: 75, MinutesPerCompletion: 6, UsableUntil: ReputationStanding.Honored),
        new("archivists:hall-clear", 9920001, "Clear the Fixture Sunken Hall", true, EvidenceLabel.Fixture, _fixture, ReputationPerCompletion: 250),
        new("wardens:oath", 9920002, "Complete the Wardens' oath quest", false, EvidenceLabel.Fixture, _fixture, ReputationPerCompletion: 500, MinutesPerCompletion: 20)
    ];

    public static readonly IReadOnlyList<TrainingEntry> Training =
    [
        new("mage:frost-ward-3", TrainingKind.ClassSpell, "Fixture Frost Ward, rank 3", 34, "Absorbs more frost damage than rank 2", _fixture, Cost: 18000L, Class: "Mage"),
        new("mage:arcane-bolt-5", TrainingKind.ClassSpell, "Fixture Arcane Bolt, rank 5", 36, "Higher base damage than rank 4", _fixture, Cost: 22000L, Class: "Mage"),
        new("rogue:feint-2", TrainingKind.ClassSpell, "Fixture Feint, rank 2", 22, "Larger threat reduction than rank 1", _fixture, Cost: 6000L, Class: "Rogue"),
        new("priest:mending-2", TrainingKind.ClassSpell, "Fixture Mending, rank 2", 12, "Heals more than rank 1", _fixture, Cost: 1200L, Class: "Priest"),
        new("riding:apprentice", TrainingKind.Riding, "Fixture apprentice riding", 40, "Faster travel on the ground", _fixture, Cost: 800000L),
        new("tailoring:artisan", TrainingKind.Profession, "Fixture artisan tailoring", 35, "Raises the tailoring skill cap", _fixture, Cost: 50000L, Profession: "tailoring", RequiredSkill: 200),
        new("weapon:staves", TrainingKind.WeaponSkill, "Fixture staff proficiency", 10, "Allows equipping staves", _fixture)
    ];

    public static readonly IReadOnlyList<QuestEntry> Quests =
    [
        new(9910001, "Survey the Marches", "Fixture Marches", 10, _fixture, Experience: 900, RewardCopper: 500L, Minutes: 8),
        new(9910002, "Marches: Lost Ledgers", "Fixture Marches", 11, _fixture, Prerequisites: [9910001], Experience: 1100, RewardCopper: 700L, Minutes: 12),
        new(9910003, "Marches: The Gatekeeper", "Fixture Marches", 14, _fixture, Prerequisites: [9910002], Experience: 1800, RewardCopper: 1500L, Minutes: 25, Group: true),
        new(9910004, "Marches: Contested Bridge", "Fixture Marches", 15, _fixture, Experience: 1500, PvpRisk: true),
        new(9910005, "Reach: Courier Run", "Fixture Reach", 20, _fixture, Experience: 2100, RewardCopper: 1800L, Minutes: 15),
        new(9910006, "Reach: Archive Fragments", "Fixture Reach", 22, _fixture, Prerequisites: [9910005], Experience: 2600, RewardCopper: 2200L, Minutes: 20, ChainKey: "archive"),
        new(9910007, "Reach: The Sunken Hall", "Fixture Reach", 24, _fixture, Experience: 4200, RewardCopper: 4000L, Minutes: 45, Group: true, Dungeon: true),
        new(9910008, "Reach: Horde Supply Lines", "Fixture Reach", 23, _fixture, Faction: "Horde", Experience: 2400, RewardCopper: 2000L, Minutes: 18),
        new(9910009, "Reach: Alliance Supply Lines", "Fixture Reach", 23, _fixture, Faction: "Alliance", Experience: 2400, RewardCopper: 2000L, Minutes: 18),
        new(9910010, "Vault: A Key in Three Parts", "Fixture Vault Approach", 30, _fixture, Prerequisites: [9910006], Experience: 3800, RewardCopper: 3500L, Minutes: 30, ChainKey: "archive", Attunement: "fixture-vault-key"),
        new(9910011, "Vault: The Second Part", "Fixture Vault Approach", 32, _fixture, Prerequisites: [9910010], Experience: 5200, Minutes: 50, Group: true, Dungeon: true, ChainKey: "archive", Attunement: "fixture-vault-key"),
        new(9910012, "Vault: The Final Part", "Fixture Vault Approach", 34, _fixture, Prerequisites: [9910011], ChainKey: "archive", Attunement: "fixture-vault-key"),
        new(9910013, "Vault: Apprentice's Errand", "Fixture Vault Approach", 33, _fixture, Class: "Mage", Experience: 3000, RewardCopper: 2500L, Minutes: 20),
        new(9910014, "Reach: Tides of Record", "Fixture Reach", 30, _fixture, Experience: 3400, Minutes: 25)
    ];

    public static CatalogItem? Item(int key) => Items.FirstOrDefault(item => item.Key.Value == key);

    public static QuestEntry? Quest(int key) => Quests.FirstOrDefault(quest => quest.Key.Value == key);

    public static ContentEntry? ContentFor(string? key) => Content.FirstOrDefault(content => content.Key.Value == key);

    public static FactionEntry? Faction(int key) => Factions.FirstOrDefault(faction => faction.Key.Value == key);

    public static AttunementDefinition? Attunement(string? key) => Attunements.FirstOrDefault(attunement => attunement.Key.Value == key);

    public static WeightSetDefinition? WeightSet(string? key) => WeightSets.FirstOrDefault(set => set.Key == key);

    public static IEnumerable<AcquisitionSource> SourcesFor(int item) => Sources.Where(source => source.Item.Value == item);

    public static bool IsStat(string? key) => Stats.Any(stat => stat.Value == key);

    /// <summary>
    /// Game inventory slot ids an item type can occupy.
    /// </summary>
    public static int[] SlotsFor(GearSlotType type) => type switch
    {
        GearSlotType.Head => [1],
        GearSlotType.Neck => [2],
        GearSlotType.Shoulder => [3],
        GearSlotType.Chest => [5],
        GearSlotType.Waist => [6],
        GearSlotType.Legs => [7],
        GearSlotType.Feet => [8],
        GearSlotType.Wrist => [9],
        GearSlotType.Hands => [10],
        GearSlotType.Finger => [11, 12],
        GearSlotType.Trinket => [13, 14],
        GearSlotType.Back => [15],
        GearSlotType.MainHand or GearSlotType.TwoHand => [16],
        GearSlotType.OffHand => [17],
        GearSlotType.Ranged => [18],
        _ => []
    };

    public static string SlotName(int slot) => slot switch
    {
        1 => "Head", 2 => "Neck", 3 => "Shoulder", 5 => "Chest", 6 => "Waist", 7 => "Legs", 8 => "Feet", 9 => "Wrist", 10 => "Hands",
        11 => "Finger 1", 12 => "Finger 2", 13 => "Trinket 1", 14 => "Trinket 2", 15 => "Back", 16 => "Main hand", 17 => "Off hand", 18 => "Ranged",
        _ => $"Slot {slot}"
    };
}
