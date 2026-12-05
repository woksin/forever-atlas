using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Inventory.Holdings;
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
    string MarketKey,
    bool HasMarketPrices,
    IEnumerable<RecipeComparison> Recipes,
    IEnumerable<CooldownChoice> CooldownGroups,
    IEnumerable<DisposalComparison> Disposals,
    IEnumerable<string> Assumptions)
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
        WorkspaceId workspaceId, string marketKey, IReadModels rm, TimeProvider clock, IEnumerable<IItemPriceLookup> priceLookups) =>
        Compare(workspaceId, marketKey, rm, clock, priceLookups, null);

    public static Task<WorkshopComparison> CompareWithVendorFloorsForWorkspace(
        WorkspaceId workspaceId, string marketKey, IReadModels rm, TimeProvider clock,
        IEnumerable<IItemPriceLookup> priceLookups, IVendorPriceLookup vendorPrices) =>
        Compare(workspaceId, marketKey, rm, clock, priceLookups, vendorPrices);

    static async Task<WorkshopComparison> Compare(
        WorkspaceId workspaceId,
        string marketKey,
        IReadModels rm,
        TimeProvider clock,
        IEnumerable<IItemPriceLookup> priceLookups,
        IVendorPriceLookup? vendorPrices)
    {
        var snapshot = await AccountSnapshot.Load(workspaceId, rm, clock);
        var state = await ProfessionState.Load(workspaceId, snapshot, rm);
        var prices = await PriceBook.Load(priceLookups, marketKey, snapshot.AvailableTotals());
        var costing = new CraftCosting(prices);
        var disposalItems = SyntheticCatalog.Items
            .Where(item => prices.Owned(item.ItemId) > 0 || SyntheticCatalog.RecipesProducing(item.ItemId).Any())
            .ToArray();
        var disposalIds = disposalItems.Select(item => item.ItemId);
        var useLegacyAuctionValues = vendorPrices is null;
        var floors = vendorPrices is null
            ? WorkshopVendorFloors.FixturesFor(disposalIds)
            : await WorkshopVendorFloors.Load(workspaceId, disposalIds, rm, vendorPrices);
        var recipes = SyntheticCatalog.Recipes.Select(recipe => RecipeFrom(
            recipe, snapshot, state, costing, floors.GetValueOrDefault(recipe.Output.ItemId), useLegacyAuctionValues)).ToArray();
        return new(
            snapshot.IsDemo, SyntheticCatalog.Version, SyntheticCatalog.Notice,
            string.IsNullOrWhiteSpace(marketKey) ? PriceBook.DefaultMarketKey : marketKey.Trim(), prices.HasMarketPrices,
            recipes,
            [.. CooldownChoices(recipes)],
            [.. disposalItems.Select(item => DisposalFrom(item, state, prices, floors.GetValueOrDefault(item.ItemId), useLegacyAuctionValues))],
            [.. AssumptionsOf(prices)]);
    }

    static RecipeComparison RecipeFrom(
        CatalogRecipe recipe, AccountSnapshot snapshot, ProfessionState state, CraftCosting costing, VendorFloorQuote? floor, bool useLegacyAuctionValues)
    {
        var prices = costing.Prices;
        var output = recipe.Output;
        var craftCost = costing.CostOf(recipe) is { } cost ? (long?)Math.Ceiling(cost) : null;
        var canUseAuction = useLegacyAuctionValues || SyntheticCatalog.Item(output.ItemId)?.IsTradeable != false;
        var buy = canUseAuction ? prices.Purchase(output.ItemId) : UnitPrice.Unknown;
        var buyCost = buy.Copper * output.Quantity;
        var vendorValue = floor?.TotalFor(output.Quantity);
        var reference = canUseAuction ? prices.Quote(output.ItemId)?.ReferenceCopper * output.Quantity : null;
        var reagents = recipe.Reagents.Select(reagent =>
        {
            var unit = costing.Cheapest(reagent.ItemId);
            return new ReagentLine(
                reagent.ItemId, SyntheticCatalog.ItemLabel(reagent.ItemId), reagent.Quantity,
                unit.UnitCopper is { } copper ? (long?)Math.Ceiling(copper) : null, unit.Basis, prices.Owned(reagent.ItemId));
        }).ToArray();
        var (verdict, explanation) = Verdict(craftCost, buyCost, buy, output.Quantity);
        return new(
            recipe.RecipeId, recipe.Name, recipe.ProfessionKey, recipe.RequiredSkill, output.ItemId, SyntheticCatalog.ItemLabel(output.ItemId),
            output.Quantity, craftCost, buyCost, buy.Basis, buy.AvailableQuantity, buy.ObservedAt, vendorValue, reference,
            craftCost is null || vendorValue is null ? null : vendorValue - craftCost,
            craftCost is null || reference is null ? null : reference - craftCost,
            verdict, explanation, recipe.CooldownGroup, recipe.CooldownHours,
            (int)Math.Min(int.MaxValue, recipe.Reagents.Min(reagent => prices.Owned(reagent.ItemId) / reagent.Quantity)),
            [.. ProducersOf(recipe, snapshot, state)], reagents) { VendorFloor = floor };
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
            var hasMaterials = recipe.Reagents.All(reagent => snapshot.AvailableTo(profession.CharacterId, reagent.ItemId) >= reagent.Quantity);
            return new RecipeProducer(
                profession.CharacterId, profession.CharacterName, profession.Skill, profession.Source, profession.Knowledge,
                profession.Knows(recipe.RecipeId), profession.Skill >= recipe.RequiredSkill, hasMaterials,
                state.CooldownStatus(profession.CharacterId, recipe.CooldownGroup, snapshot.Now), cooldown?.ReadyAt);
        });

    static IEnumerable<CooldownChoice> CooldownChoices(IEnumerable<RecipeComparison> recipes)
    {
        foreach (var group in recipes.Where(recipe => recipe.CooldownGroup is not null).GroupBy(recipe => recipe.CooldownGroup!))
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
            expected, status, known.Length == 0 ? Unknown : known[0].Name, known.Length > 1, evidence) { VendorFloor = floor };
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
    public VendorFloorQuote? VendorFloor { get; init; }
}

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
    DateTimeOffset? CooldownReadyAt);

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
}
