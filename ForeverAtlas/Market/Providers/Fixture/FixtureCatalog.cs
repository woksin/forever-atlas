namespace ForeverAtlas.Market.Providers.Fixture;

/// <summary>
/// The synthetic item list of the offline fixture. Names and identifiers are illustrative and were not verified against a game catalog.
/// Every price level here is invented.
/// </summary>
public static class FixtureCatalog
{
    public static readonly IReadOnlyList<FixtureItem> Items =
    [
        // Materials: cloth, ore, bars, leather, herbs, enchanting.
        new(2589, "Linen Cloth", ItemCategories.Material, 45, 260, 0),
        new(2592, "Wool Cloth", ItemCategories.Material, 310, 140, 0),
        new(4306, "Silk Cloth", ItemCategories.Material, 420, 180, 0),
        new(4338, "Mageweave Cloth", ItemCategories.Material, 610, 200, 0),
        new(14047, "Runecloth", ItemCategories.Material, 880, 320, 0),
        new(2996, "Bolt of Linen Cloth", ItemCategories.Material, 110, 60, 0.02),
        new(4305, "Bolt of Silk Cloth", ItemCategories.Material, 1900, 40, 0.03),
        new(4339, "Bolt of Mageweave", ItemCategories.Material, 3300, 36, 0.03),
        new(14048, "Bolt of Runecloth", ItemCategories.Material, 4700, 48, 0.02),
        new(2770, "Copper Ore", ItemCategories.Material, 160, 150, 0),
        new(2771, "Tin Ore", ItemCategories.Material, 240, 90, 0),
        new(2772, "Iron Ore", ItemCategories.Material, 720, 110, 0),
        new(3858, "Mithril Ore", ItemCategories.Material, 1450, 120, 0),
        new(10620, "Thorium Ore", ItemCategories.Material, 2900, 160, 0),
        new(2840, "Copper Bar", ItemCategories.Material, 190, 120, 0),
        new(3575, "Iron Bar", ItemCategories.Material, 830, 80, 0),
        new(3860, "Mithril Bar", ItemCategories.Material, 1650, 90, 0),
        new(12359, "Thorium Bar", ItemCategories.Material, 3200, 110, 0),
        new(2318, "Light Leather", ItemCategories.Material, 95, 170, 0),
        new(2319, "Medium Leather", ItemCategories.Material, 210, 130, 0),
        new(4234, "Heavy Leather", ItemCategories.Material, 520, 140, 0),
        new(4304, "Thick Leather", ItemCategories.Material, 940, 150, 0),
        new(8170, "Rugged Leather", ItemCategories.Material, 1700, 190, 0),
        new(2447, "Peacebloom", ItemCategories.Material, 70, 120, 0),
        new(765, "Silverleaf", ItemCategories.Material, 65, 110, 0),
        new(2450, "Briarthorn", ItemCategories.Material, 380, 70, 0.01),
        new(3820, "Stranglekelp", ItemCategories.Material, 1250, 60, 0.02),
        new(8838, "Sungrass", ItemCategories.Material, 2100, 80, 0.01),
        new(13463, "Dreamfoil", ItemCategories.Material, 4200, 110, 0),
        new(10940, "Strange Dust", ItemCategories.Material, 260, 140, 0),
        new(11083, "Soul Dust", ItemCategories.Material, 540, 90, 0.01),
        new(11137, "Vision Dust", ItemCategories.Material, 1350, 80, 0.01),
        new(16204, "Illusion Dust", ItemCategories.Material, 5400, 70, 0.01),
        new(14344, "Large Brilliant Shard", ItemCategories.Material, 61000, 14, 0.04),
        new(7078, "Essence of Fire", ItemCategories.Material, 48000, 12, 0.05),

        // Consumables.
        new(118, "Minor Healing Potion", ItemCategories.Consumable, 55, 40, 0.03),
        new(929, "Healing Potion", ItemCategories.Consumable, 460, 45, 0.02),
        new(3928, "Superior Healing Potion", ItemCategories.Consumable, 3100, 50, 0.01),
        new(13446, "Major Healing Potion", ItemCategories.Consumable, 9800, 70, 0),
        new(13444, "Major Mana Potion", ItemCategories.Consumable, 14500, 60, 0),
        new(9206, "Elixir of Giants", ItemCategories.Consumable, 21000, 30, 0.02),
        new(13452, "Elixir of the Mongoose", ItemCategories.Consumable, 39000, 34, 0.01),
        new(13510, "Flask of the Titans", ItemCategories.Consumable, 780000, 5, 0.08),
        new(8545, "Heavy Mageweave Bandage", ItemCategories.Consumable, 1100, 40, 0.03),
        new(14530, "Heavy Runecloth Bandage", ItemCategories.Consumable, 2400, 60, 0.02),

        // Gear: crafted and bind-on-equip pieces, thinly listed.
        new(10050, "Mageweave Bag", ItemCategories.Gear, 24000, 6, 0.05),
        new(14046, "Runecloth Bag", ItemCategories.Gear, 62000, 8, 0.04),
        new(7054, "Robe of Power", ItemCategories.Gear, 185000, 2, 0.22),
        new(10021, "Dreamweave Vest", ItemCategories.Gear, 142000, 2, 0.25),
        new(15063, "Devilsaur Gauntlets", ItemCategories.Gear, 910000, 1, 0.30),
        new(15062, "Devilsaur Leggings", ItemCategories.Gear, 1240000, 1, 0.32),
        new(12640, "Lionheart Helm", ItemCategories.Gear, 6800000, 1, 0.45),

        // Recipes: sparse listings, long gaps.
        new(14514, "Pattern: Robe of the Void", ItemCategories.Recipe, 950000, 1, 0.40),
        new(14483, "Pattern: Felcloth Pants", ItemCategories.Recipe, 78000, 1, 0.28),
        new(13493, "Recipe: Greater Arcane Elixir", ItemCategories.Recipe, 430000, 1, 0.35),
        new(13518, "Recipe: Flask of Petrification", ItemCategories.Recipe, 3900000, 1, 0.55),
        new(16221, "Formula: Enchant Chest - Major Health", ItemCategories.Recipe, 260000, 1, 0.33)
    ];
}
