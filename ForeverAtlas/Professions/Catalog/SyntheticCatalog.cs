namespace ForeverAtlas.Professions.Catalog;

/// <summary>
/// A small synthetic catalog. Item names are placeholders and every price, skill threshold, cooldown and
/// disenchant rate is invented for the demo; none of it is verified game data.
/// </summary>
public static class SyntheticCatalog
{
    public const string Version = "synthetic-fixture-v1";

    public const string Notice =
        "Synthetic fixture catalog: vendor prices, skill thresholds, cooldowns and disenchant rates are invented demo values, not verified game data.";

    public const string Tailoring = "tailoring";
    public const string Leatherworking = "leatherworking";
    public const string Alchemy = "alchemy";
    public const string Enchanting = "enchanting";

    public const int SilkCloth = 4306;
    public const int BoltOfSilk = 4305;
    public const int MageweaveCloth = 4338;
    public const int BoltOfMageweave = 4339;
    public const int FineThread = 2321;
    public const int SilkenThread = 4291;
    public const int HeavySilkenThread = 8343;
    public const int CrimsonSilkVest = 7058;
    public const int BlackMageweaveVest = 9998;
    public const int BlackMageweaveGloves = 10003;
    public const int HeavyLeather = 4234;
    public const int ThickLeather = 4304;
    public const int ThickArmorKit = 8173;
    public const int NightscapeHeadband = 8176;
    public const int IronBar = 3575;
    public const int GoldBar = 3577;
    public const int MithrilBar = 3860;
    public const int TruesilverBar = 6037;
    public const int VisionDust = 11137;
    public const int LesserNetherEssence = 11174;

    public const int BoltOfSilkRecipe = 900001;
    public const int BoltOfMageweaveRecipe = 900002;
    public const int CrimsonSilkVestRecipe = 900003;
    public const int BlackMageweaveVestRecipe = 900004;
    public const int BlackMageweaveGlovesRecipe = 900005;
    public const int ThickLeatherRecipe = 900011;
    public const int ThickArmorKitRecipe = 900012;
    public const int NightscapeHeadbandRecipe = 900013;
    public const int TransmuteGoldRecipe = 900021;
    public const int TransmuteTruesilverRecipe = 900022;

    public const string TransmuteCooldown = "transmute";

    static readonly DisenchantTable _clothArmor = new(125, [new(VisionDust, 0.75m, 2.5m), new(LesserNetherEssence, 0.25m, 1.5m)]);

    public static readonly IReadOnlyList<CatalogItem> Items =
    [
        new(SilkCloth, "Silk Cloth", null, 150),
        new(BoltOfSilk, "Bolt of Silk Cloth", null, 600),
        new(MageweaveCloth, "Mageweave Cloth", null, 250),
        new(BoltOfMageweave, "Bolt of Mageweave", null, 1250),
        new(FineThread, "Fine Thread", 100, 25),
        new(SilkenThread, "Silken Thread", 500, 125),
        new(HeavySilkenThread, "Heavy Silken Thread", 2000, 500),
        new(CrimsonSilkVest, "Crimson Silk Vest", null, 800, IsDisenchantable: true, Disenchant: _clothArmor),
        new(BlackMageweaveVest, "Black Mageweave Vest", null, 3100, IsDisenchantable: true, Disenchant: _clothArmor),
        new(BlackMageweaveGloves, "Black Mageweave Gloves", null, 3600, IsDisenchantable: true),
        new(HeavyLeather, "Heavy Leather", null, 150),
        new(ThickLeather, "Thick Leather", null, 300),
        new(ThickArmorKit, "Thick Armor Kit", null, 1500),
        new(NightscapeHeadband, "Nightscape Headband", null, 2800, IsDisenchantable: true, Disenchant: _clothArmor),
        new(IronBar, "Iron Bar", null, 200),
        new(GoldBar, "Gold Bar", null, 600),
        new(MithrilBar, "Mithril Bar", null, 400),
        new(TruesilverBar, "Truesilver Bar", null, 1250),
        new(VisionDust, "Vision Dust", null, null),
        new(LesserNetherEssence, "Lesser Nether Essence", null, null)
    ];

    public static readonly IReadOnlyList<CatalogRecipe> Recipes =
    [
        new(BoltOfSilkRecipe, "Bolt of Silk Cloth", Tailoring, 125, 135, 140, 145, [new(SilkCloth, 4)], new(BoltOfSilk, 1), 500),
        new(BoltOfMageweaveRecipe, "Bolt of Mageweave", Tailoring, 175, 180, 182, 185, [new(MageweaveCloth, 5)], new(BoltOfMageweave, 1), 1000),
        new(CrimsonSilkVestRecipe, "Crimson Silk Vest", Tailoring, 185, 205, 215, 225,
            [new(BoltOfSilk, 4), new(FineThread, 2)], new(CrimsonSilkVest, 1), 2500),
        new(BlackMageweaveVestRecipe, "Black Mageweave Vest", Tailoring, 205, 220, 235, 250,
            [new(BoltOfMageweave, 2), new(SilkenThread, 3)], new(BlackMageweaveVest, 1), 4000),
        new(BlackMageweaveGlovesRecipe, "Black Mageweave Gloves", Tailoring, 215, 230, 245, 260,
            [new(BoltOfMageweave, 2), new(HeavySilkenThread, 2)], new(BlackMageweaveGloves, 1), 4500),
        new(ThickLeatherRecipe, "Thick Leather", Leatherworking, 200, 200, 202, 205, [new(HeavyLeather, 5)], new(ThickLeather, 1), 1000),
        new(ThickArmorKitRecipe, "Thick Armor Kit", Leatherworking, 200, 220, 230, 240,
            [new(ThickLeather, 5), new(SilkenThread, 1)], new(ThickArmorKit, 1), 3000),
        new(NightscapeHeadbandRecipe, "Nightscape Headband", Leatherworking, 205, 225, 235, 245,
            [new(ThickLeather, 5), new(SilkenThread, 2)], new(NightscapeHeadband, 1), 3500),
        new(TransmuteGoldRecipe, "Transmute: Iron to Gold", Alchemy, 225, 240, 260, 280,
            [new(IronBar, 1)], new(GoldBar, 1), 5000, TransmuteCooldown, 48),
        new(TransmuteTruesilverRecipe, "Transmute: Mithril to Truesilver", Alchemy, 225, 240, 260, 280,
            [new(MithrilBar, 1)], new(TruesilverBar, 1), 5000, TransmuteCooldown, 48)
    ];

    static readonly Dictionary<int, CatalogItem> _items = Items.ToDictionary(item => item.ItemId);
    static readonly Dictionary<int, CatalogRecipe> _recipes = Recipes.ToDictionary(recipe => recipe.RecipeId);

    public static IEnumerable<string> ProfessionKeys => Recipes.Select(recipe => recipe.ProfessionKey).Append(Enchanting).Distinct();

    public static CatalogItem? Item(int itemId) => _items.GetValueOrDefault(itemId);

    public static CatalogRecipe? Recipe(int recipeId) => _recipes.GetValueOrDefault(recipeId);

    public static string? ItemName(int itemId) => Item(itemId)?.Name;

    /// <summary>
    /// The catalog name, or a neutral label carrying the ID when the item is not in the catalog.
    /// </summary>
    public static string ItemLabel(int itemId) => ItemName(itemId) ?? $"Item #{itemId}";

    public static IEnumerable<CatalogRecipe> RecipesProducing(int itemId) => Recipes.Where(recipe => recipe.Output.ItemId == itemId);

    public static IEnumerable<CatalogRecipe> RecipesUsing(int itemId) =>
        Recipes.Where(recipe => recipe.Reagents.Any(reagent => reagent.ItemId == itemId));

    public static IEnumerable<CatalogRecipe> RecipesOf(string professionKey) =>
        Recipes.Where(recipe => recipe.ProfessionKey == professionKey);
}
