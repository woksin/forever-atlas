using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Market.Analytics;
using ForeverAtlas.Market;
using ForeverAtlas.Market.Selling.ListingValues;
using ForeverAtlas.Professions.Catalog;
using ForeverAtlas.Professions.Matrix;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Workshop.Comparison.Compare;

/// <summary>
/// Craft versus buy for every catalog recipe, and vendor versus auction versus disenchant for items on hand.
/// A value that cannot be supported by a price or a rate stays unknown and says what is missing.
/// </summary>
[ReadModel]
public record WorkshopComparison(
    bool IsDemo,
    string CatalogVersion,
    string CatalogNotice,
    MarketKey MarketKey,
    bool HasMarketPrices,
    IEnumerable<RecipeComparison> Recipes,
    IEnumerable<CooldownChoice> CooldownGroups,
    IEnumerable<DisposalComparison> Disposals,
    IEnumerable<string> Assumptions,
    IEnumerable<string> StatedDefaults)
{
    public const string CraftCheaper = "craft";
    public const string BuyCheaper = "buy";
    public const string Unknown = "unknown";

    public const string DisenchantValued = "valued";
    public const string DisenchantNotApplicable = "not-applicable";
    public const string DisenchantUnknownDistribution = "unknown-distribution";
    public const string DisenchantUnvalued = "unvalued";
    public const string DisenchantNoEligibleCharacter = "no-eligible-character";
    public const string DisenchantNotTradeable = "outputs-not-tradeable";

    // Legacy fixture comparison used by Today, which labels its vendor evidence as synthetic.
    public static Task<WorkshopComparison> CompareForWorkspace(
        WorkspaceId workspaceId, string marketKey, IReadModels rm, TimeProvider clock, IEnumerable<IItemPriceLookup> priceLookups, AccountSnapshots? snapshots = null) =>
        Compare(workspaceId, marketKey, rm, clock, priceLookups, null, snapshots: snapshots);

    public static Task<WorkshopComparison> CompareWithVendorFloorsForWorkspace(
        WorkspaceId workspaceId, string marketKey, IReadModels rm, TimeProvider clock,
        IEnumerable<IItemPriceLookup> priceLookups, IVendorPriceLookup vendorPrices, AccountSnapshots? snapshots = null) =>
        Compare(workspaceId, marketKey, rm, clock, priceLookups, vendorPrices, snapshots: snapshots);

    public static async Task<WorkshopComparison> CompareWithListingValuesForWorkspace(
        WorkspaceId workspaceId, string marketKey, MarketKey? listingMarketKey, IReadModels rm, TimeProvider clock,
        IEnumerable<IItemPriceLookup> priceLookups, IVendorPriceLookup vendorPrices, MarketAnalyticsStore analytics, AccountSnapshots snapshots)
    {
        var comparison = await CompareWithVendorFloorsForWorkspace(workspaceId, marketKey, rm, clock, priceLookups, vendorPrices, snapshots);
        if (comparison.IsDemo || listingMarketKey is null) return comparison;

        var listingValues = new CraftListingValues(priceLookups, rm, clock, analytics);
        return comparison with { Recipes = await listingValues.AddTo(comparison.Recipes, workspaceId, listingMarketKey) };
    }

    internal static async Task<WorkshopComparison> Compare(
        WorkspaceId workspaceId,
        string marketKey,
        IReadModels rm,
        TimeProvider clock,
        IEnumerable<IItemPriceLookup> priceLookups,
        IVendorPriceLookup? vendorPrices,
        AccountSnapshot? account = null, AccountSnapshots? snapshots = null)
    {
        var snapshot = account ?? (snapshots is null ? await AccountSnapshot.Load(workspaceId, rm, clock) : await snapshots.Read(workspaceId, rm));
        var state = await ProfessionState.Load(workspaceId, snapshot, rm);
        var prices = await PriceBook.Load(priceLookups, marketKey, snapshot.AvailableTotals(), state.Catalog.ObservedItems, workspaceId);
        var costing = new CraftCosting(prices, state.Catalog);
        var disposalItems = SyntheticCatalog.Items
            .Where(item => prices.Owned(item.ItemId) > 0 || state.Catalog.Producing(item.ItemId).Any())
            .ToArray();
        var floorIds = disposalItems.Select(item => item.ItemId)
            .Concat(state.Catalog.Recipes.Where(recipe => recipe.Output.ItemId > 0).Select(recipe => recipe.Output.ItemId))
            .Distinct()
            .ToArray();
        var useLegacyAuctionValues = vendorPrices is null;
        var floors = vendorPrices is null
            ? WorkshopVendorFloors.FixturesFor(floorIds)
            : await WorkshopVendorFloors.Load(workspaceId, floorIds, rm, vendorPrices);
        var recipes = state.Catalog.Recipes.Select(recipe => RecipeFrom(
            recipe, snapshot, state, costing, floors.GetValueOrDefault(recipe.Output.ItemId), useLegacyAuctionValues)).ToArray();
        return new(
            snapshot.IsDemo, SyntheticCatalog.Version, SyntheticCatalog.Notice,
            string.IsNullOrWhiteSpace(marketKey) ? PriceBook.DefaultMarketKey : marketKey.Trim(), prices.HasMarketPrices,
            recipes,
            [.. CooldownChoices(recipes)],
            [.. disposalItems.Select(item => DisposalFrom(item, state, prices, floors.GetValueOrDefault(item.ItemId), useLegacyAuctionValues))],
            [.. AssumptionsOf(prices), .. prices.SourceEvidence()],
            [.. StatedDefaultsOf(recipes)]);
    }

    static RecipeComparison RecipeFrom(
        CatalogRecipe recipe, AccountSnapshot snapshot, ProfessionState state, CraftCosting costing, VendorFloorQuote? floor, bool useLegacyAuctionValues)
    {
        var output = recipe.Output;
        var craftCost = costing.CostOf(recipe) is { } cost ? (long?)Math.Ceiling(cost) : null;
        var values = OutputValuesOf(recipe, costing.Prices, floor, useLegacyAuctionValues);
        var (verdict, explanation) = RecipeVerdict(recipe, values, craftCost);
        return new RecipeComparison(
            recipe.RecipeId, recipe.Name, recipe.ProfessionKey, recipe.RequiredSkill, output.ItemId,
            OutputLabel(recipe), output.Quantity, craftCost, values.BuyCost, values.Buy.Basis, values.Buy.AvailableQuantity, values.Buy.ObservedAt,
            values.VendorValue, values.Reference,
            values.VendorValue - craftCost, values.Reference - craftCost,
            verdict, explanation, recipe.CooldownGroup, recipe.CooldownHours, CraftsFromOwned(recipe, costing.Prices),
            [.. ProducersOf(recipe, snapshot, state)], [.. ReagentsOf(recipe, costing)])
        {
            MarketHistoryDepth = costing.Prices.Quote(output.ItemId)?.HistoryDepth,
            CatalogSource = recipe.IsObserved ? "observed" : "synthetic",
            MaxOutputQuantity = recipe.LatestObservation?.Recipe.MaxMade,
            VendorFloor = floor,
            Observations = recipe.Observations.Select(row => new RecipeProvenance(row.CharacterId,
                snapshot.Characters.First(character => character.Id == row.CharacterId).Name.Value, row.ObservedAt)).ToArray()
        };
    }

    static string OutputLabel(CatalogRecipe recipe) => !recipe.IsObserved ? SyntheticCatalog.ItemLabel(recipe.Output.ItemId) :
        recipe.Output.ItemId > 0 ? $"Item #{recipe.Output.ItemId}" : "Unknown item";

    static int CraftsFromOwned(CatalogRecipe recipe, PriceBook prices) => recipe.HasKnownReagents && recipe.Reagents.Count != 0
        ? (int)Math.Min(int.MaxValue, recipe.Reagents.Min(reagent => prices.Owned(reagent.ItemId) / reagent.Quantity)) : 0;

    static OutputValues OutputValuesOf(CatalogRecipe recipe, PriceBook prices, VendorFloorQuote? floor, bool useLegacyAuctionValues)
    {
        if (recipe.Output is not { ItemId: > 0, Quantity: > 0 } output)
        {
            return new(UnitPrice.Unknown, null, null, null);
        }

        var canUseAuction = useLegacyAuctionValues || SyntheticCatalog.Item(output.ItemId)?.IsTradeable != false;
        var buy = canUseAuction ? prices.Purchase(output.ItemId) : UnitPrice.Unknown;
        return new(buy, buy.Copper * output.Quantity, floor?.TotalFor(output.Quantity),
            canUseAuction ? prices.Quote(output.ItemId)?.ReferenceCopper * output.Quantity : null);
    }

    static (string Verdict, string Explanation) RecipeVerdict(CatalogRecipe recipe, OutputValues values, long? craftCost) =>
        !recipe.HasKnownReagents ? (Unknown, "The client did not expose all reagent details.") :
        recipe.Output is not { ItemId: > 0, Quantity: > 0 } ? (Unknown, "The client did not expose an item and minimum quantity for the output.") :
        Verdict(craftCost, values.BuyCost, values.Buy, recipe.Output.Quantity);

    static IEnumerable<ReagentLine> ReagentsOf(CatalogRecipe recipe, CraftCosting costing) => recipe.IsObserved
        ? (recipe.LatestObservation?.Recipe.Reagents ?? []).Select(reagent => ReagentFrom(reagent.ItemId, reagent.Count, reagent.Name, costing))
        : recipe.Reagents.Select(reagent => ReagentFrom(reagent.ItemId, reagent.Quantity, SyntheticCatalog.ItemLabel(reagent.ItemId), costing));

    sealed record OutputValues(UnitPrice Buy, long? BuyCost, long? VendorValue, long? Reference);

    static ReagentLine ReagentFrom(int? itemId, int? count, string? name, CraftCosting costing)
    {
        var unit = itemId.HasValue ? costing.Cheapest(itemId.Value) : ItemCost.Unknown;
        return new(itemId ?? 0, name ?? (itemId is { } id ? $"Item #{id}" : "Unknown reagent"), count ?? 0,
            unit.UnitCopper is { } copper ? (long?)Math.Ceiling(copper) : null, unit.Basis, itemId is { } item ? costing.Prices.Owned(item) : 0);
    }

    static (string Verdict, string Explanation) Verdict(long? craftCost, long? buyCost, UnitPrice buy, int quantity)
    {
        if (craftCost is null)
        {
            return (Unknown, "A reagent has no known price, so the craft cost is unknown.");
        }

        if (buyCost is null)
        {
            return (Unknown, "No vendor or auction price is known for the output, so buying cannot be compared.");
        }

        if (buy.AvailableQuantity is { } available && available < quantity)
        {
            return (Unknown, $"Only {available} are listed; the price of the rest is unknown.");
        }

        return craftCost < buyCost
            ? (CraftCheaper, "Crafting costs less than the buy price, before the value of time.")
            : (BuyCheaper, "Buying costs no more than the reagents.");
    }

    static IEnumerable<RecipeProducer> ProducersOf(CatalogRecipe recipe, AccountSnapshot snapshot, ProfessionState state) =>
        state.Professions.Where(profession => profession.ProfessionKey == recipe.ProfessionKey).Select(profession =>
        {
            var cooldown = recipe.CooldownGroup is null ? null : state.CooldownOf(profession.CharacterId, recipe.CooldownGroup);
            var hasMaterials = recipe.HasKnownReagents && recipe.Reagents.All(reagent => snapshot.AvailableTo(profession.CharacterId, reagent.ItemId) >= reagent.Quantity);
            return new RecipeProducer(
                profession.CharacterId, profession.CharacterName, profession.Skill, profession.Source, profession.Knowledge,
                profession.Knows(recipe.RecipeId), recipe.IsObserved ? profession.Knows(recipe.RecipeId) : profession.SkillKnown && profession.Skill >= recipe.RequiredSkill, hasMaterials,
                state.CooldownStatus(profession.CharacterId, recipe.CooldownGroup, snapshot.Now), cooldown?.ReadyAt)
            {
                IsSkillKnown = profession.SkillKnown
            };
        });

    static IEnumerable<CooldownChoice> CooldownChoices(IEnumerable<RecipeComparison> recipes)
    {
        foreach (var group in recipes.Where(recipe => recipe.CooldownGroup is not null && recipe.CatalogSource == "synthetic").GroupBy(recipe => recipe.CooldownGroup!))
        {
            var ranked = group
                .Select(recipe => (Recipe: recipe, Margin: recipe.MarketMarginCopper ?? recipe.VendorMarginCopper,
                    Basis: recipe.MarketMarginCopper is not null ? PriceBasis.Auction : recipe.VendorMarginCopper is not null ? PriceBasis.Vendor : PriceBasis.Unknown))
                .ToArray();
            var best = ranked.Where(entry => entry.Margin is not null).OrderByDescending(entry => entry.Margin).ThenBy(entry => entry.Recipe.RecipeId).FirstOrDefault();
            var allValued = ranked.All(entry => entry.Margin is not null);
            yield return new(
                group.Key, group.Max(recipe => recipe.CooldownHours), [.. group.Select(recipe => recipe.RecipeName)],
                allValued ? best.Recipe?.RecipeName : null, allValued ? best.Margin : null, allValued ? best.Basis : PriceBasis.Unknown,
                allValued
                    ? "These recipes share one cooldown per character: only one can be made per cooldown. The margin is per cooldown use."
                    : "These recipes share one cooldown per character. A margin is unknown for at least one of them, so no best use is named.")
            {
                VendorFloor = allValued && best.Basis == PriceBasis.Vendor ? best.Recipe?.VendorFloor : null
            };
        }
    }

    static DisposalComparison DisposalFrom(
        CatalogItem item, ProfessionState state, PriceBook prices, VendorFloorQuote? floor, bool useLegacyAuctionValues)
    {
        var quote = item.IsTradeable || useLegacyAuctionValues ? prices.Quote(item.ItemId) : null;
        var (status, expected, explanation) = Disenchant(item, state, prices);
        var options = new (string Name, long? Value)[]
        {
            (PriceBasis.Vendor, floor?.UnitCopper),
            (PriceBasis.Auction, item.IsTradeable ? quote?.ReferenceCopper : null),
            ("disenchant", status == DisenchantValued ? expected : null)
        };
        var known = options.Where(option => option.Value is not null).OrderByDescending(option => option.Value).ToArray();
        var evidence = new List<string> { explanation };
        if (quote?.ReferenceCopper is null)
        {
            evidence.Add("No auction reference price for this item.");
        }
        else
        {
            evidence.Add("The auction value is a gross reference price: fees are not deducted and a sale is not guaranteed.");
        }

        if (known.Length == 1)
        {
            evidence.Add("Only one value is known, so this is not a ranking.");
        }

        return new(
            item.ItemId, item.Name, prices.Owned(item.ItemId), floor?.UnitCopper, quote?.ReferenceCopper, quote?.ObservedAt,
            expected, status, known.Length == 0 ? Unknown : known[0].Name, known.Length > 1, evidence) { VendorFloor = floor, MarketHistoryDepth = quote?.HistoryDepth };
    }

    static (string Status, long? Expected, string Explanation) Disenchant(CatalogItem item, ProfessionState state, PriceBook prices)
    {
        if (!item.IsDisenchantable)
        {
            return (DisenchantNotApplicable, null, "This item cannot be disenchanted.");
        }

        if (item.Disenchant is not { } table)
        {
            return (DisenchantUnknownDistribution, null, "The disenchant outcome distribution is unknown, so no disenchant value is given.");
        }

        var total = 0m;
        foreach (var outcome in table.Outcomes)
        {
            if (SyntheticCatalog.Item(outcome.ItemId)?.IsTradeable == false)
            {
                return (DisenchantNotTradeable, null, $"{SyntheticCatalog.ItemLabel(outcome.ItemId)} cannot be traded, so it has no recoverable value here.");
            }

            if (prices.Recoverable(outcome.ItemId).Copper is not { } value)
            {
                return (DisenchantUnvalued, null, $"No price is known for {SyntheticCatalog.ItemLabel(outcome.ItemId)}, so the disenchant result cannot be valued.");
            }

            total += outcome.Probability * outcome.AverageQuantity * value;
        }

        var expected = (long)Math.Floor(total);
        var eligible = state.Professions
            .Where(profession => profession.ProfessionKey == SyntheticCatalog.Enchanting && profession.Skill >= table.RequiredEnchantingSkill)
            .Select(profession => profession.CharacterName)
            .ToArray();
        return eligible.Length == 0
            ? (DisenchantNoEligibleCharacter, expected,
                $"Expected value from fixture rates, but no character is known to have enchanting {table.RequiredEnchantingSkill}.")
            : (DisenchantValued, expected,
                $"Expected value over many disenchants, from fixture rates; a single result varies. Eligible: {string.Join(", ", eligible)}.");
    }

    internal static IEnumerable<string> StatedDefaultsOf(IEnumerable<RecipeComparison> recipes)
    {
        if (recipes.Any(recipe => recipe.Reagents.Any(reagent => reagent.Basis == PriceBasis.OwnedFloor)))
        {
            yield return "A reagent with no purchase price counts at the vendor sale value of the stock you own.";
        }
    }

    static IEnumerable<string> AssumptionsOf(PriceBook prices)
    {
        yield return SyntheticCatalog.Notice;
        yield return prices.HasMarketPrices
            ? "Auction prices come from the registered market source. An ask is not a realized sale, and reference prices are gross of fees."
            : "No market source is registered: auction prices are unknown and are not replaced by a guess.";
        yield return "Craft cost is the cheapest known route per reagent: vendor, auction ask, crafting the intermediate, or the vendor sale value of owned stock as its lowest opportunity cost.";
        yield return "Margins leave out auction fees, deposits and the chance that an item does not sell, because those rules are not verified for this game build.";
        yield return "Skill-up value is not part of any margin here; it is counted only in the skill path plan.";
    }
}

public record RecipeComparison(
    int RecipeId,
    string RecipeName,
    string ProfessionKey,
    int RequiredSkill,
    int OutputItemId,
    string OutputName,
    int OutputQuantity,
    long? CraftCostCopper,
    long? BuyCopper,
    string BuyBasis,
    long? BuyAvailableQuantity,
    DateTimeOffset? BuyObservedAt,
    long? VendorSellCopper,
    long? MarketReferenceCopper,
    long? VendorMarginCopper,
    long? MarketMarginCopper,
    string Verdict,
    string Explanation,
    string? CooldownGroup,
    int? CooldownHours,
    int MaxCraftsFromOwned,
    IEnumerable<RecipeProducer> Producers,
    IEnumerable<ReagentLine> Reagents)
{
    public string CatalogSource { get; init; } = "synthetic";
    public ListingValue? SellThroughValue { get; init; }
    public int? MaxOutputQuantity { get; init; }
    public IEnumerable<RecipeProvenance> Observations { get; init; } = [];
    public VendorFloorQuote? VendorFloor { get; init; }
    public PriceHistoryDepth? MarketHistoryDepth { get; init; }
}

public record RecipeProvenance(CharacterId CharacterId, string CharacterName, DateTimeOffset ObservedAt);

/// <summary>
/// A character with the profession of a recipe, and whether it can make the recipe now.
/// </summary>
public record RecipeProducer(
    CharacterId CharacterId,
    string CharacterName,
    int Skill,
    string Source,
    string Knowledge,
    bool KnowsRecipe,
    bool MeetsSkill,
    bool HasAllMaterials,
    string CooldownStatus,
    DateTimeOffset? CooldownReadyAt)
{
    public bool IsSkillKnown { get; init; } = true;
}

public record ReagentLine(int ItemId, string Name, int Quantity, long? UnitCopper, string Basis, long OwnedQuantity);

/// <summary>
/// Recipes that share one cooldown, and the best known use of it. No best use is named while a margin is unknown.
/// </summary>
public record CooldownChoice(
    string CooldownGroup,
    int? CooldownHours,
    IEnumerable<string> Recipes,
    string? BestRecipeName,
    long? BestMarginCopper,
    string MarginBasis,
    string Note)
{
    public VendorFloorQuote? VendorFloor { get; init; }
}

public record DisposalComparison(
    int ItemId,
    string Name,
    long OwnedQuantity,
    long? VendorCopper,
    long? AuctionReferenceCopper,
    DateTimeOffset? AuctionObservedAt,
    long? DisenchantExpectedCopper,
    string DisenchantStatus,
    string BestKnown,
    bool IsRanked,
    IEnumerable<string> Evidence)
{
    public VendorFloorQuote? VendorFloor { get; init; }
    public PriceHistoryDepth? MarketHistoryDepth { get; init; }
}
