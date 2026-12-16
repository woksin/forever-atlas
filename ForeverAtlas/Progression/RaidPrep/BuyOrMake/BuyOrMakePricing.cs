using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Inventory.Restock.VendorRun;
using ForeverAtlas.Professions.Catalog;
using ForeverAtlas.Professions.Matrix;
using ForeverAtlas.Workshop.Crafting.VendorSightings;

namespace ForeverAtlas.Progression.RaidPrep.BuyOrMake;

internal sealed class BuyOrMakePricing(IReadOnlyDictionary<int, ComparisonPrice> asks, IReadOnlyDictionary<int, long> holdings,
    RecipeVendorSnapshot[] merchants, bool demo)
{
    readonly ILookup<int, (RecipeVendorSnapshot Vendor, RecipeVendorItem Item)> _offers = VendorRunRouting.Offers(merchants);
    internal static KnownCraft[] RecipesFor(int itemId, ProfessionState state, bool demo) =>
        [.. state.Catalog.Producing(itemId).Where(recipe => recipe.IsObserved || demo)
            .OrderBy(recipe => recipe.RecipeId).SelectMany(recipe => state.Professions
                .Where(profession => profession.Knows(recipe.RecipeId))
                .Select(profession => profession.CharacterName).Order(StringComparer.Ordinal).Take(1)
                .Select(name => new KnownCraft(recipe, name)))];

    internal static Dictionary<int, ComparisonPrice> Asks(IReadOnlyDictionary<int, ItemPriceQuote> quotes, bool demo) =>
        quotes.Where(entry => entry.Value.IsFixture == demo && entry.Value.AskCopper is > 0 and <= VendorFloorQuote.MaxSafeCopper &&
            !string.IsNullOrWhiteSpace(entry.Value.Source)).ToDictionary(entry => entry.Key,
                entry => new ComparisonPrice(entry.Value.AskCopper!.Value, entry.Value.Source, entry.Value.ObservedAt));

    internal BuyOrMakeRow Compare(ComparisonCandidate candidate)
    {
        var ask = asks.GetValueOrDefault(candidate.ItemId);
        var buy = ask is not null ? ForUnits(ask.Copper, candidate.Quantity) : null;
        var make = candidate.Recipes.Select(recipe => PriceCraft(recipe, candidate.Quantity))
            .MinBy(estimate => estimate.Copper ?? long.MaxValue)!;
        var cheaper = buy < make.Copper ? CheaperOption.Buy : make.Copper < buy ? CheaperOption.Make : CheaperOption.Neither;
        return new(candidate.ItemId, candidate.Name ?? make.RecipeName, candidate.Quantity, ask, buy, make.Copper,
            make.Crafter, make.Reagents, cheaper);
    }

    CraftEstimate PriceCraft(KnownCraft known, long quantity)
    {
        var cost = CraftCosting.CostDirect(known.Recipe, quantity, holdings, PriceReagent);
        return new(known.Crafter, known.Recipe.Name, cost.Copper, cost.Reagents);
    }

    (ReagentEstimate Reagent, long? Copper) PriceReagent(DirectReagentNeed need)
    {
        var (price, copper) = asks.GetValueOrDefault(need.ItemId) is { } ask
            ? (ask, ForUnits(ask.Copper, need.ToBuy)) : VendorPrice(need);
        var name = need.Name ?? (demo ? SyntheticCatalog.Item(need.ItemId)?.Name : null);
        return (new(need.ItemId, name, need.Needed, need.Held, price), copper);
    }

    (ComparisonPrice? Price, long? Cost) VendorPrice(DirectReagentNeed need)
    {
        if (demo && SyntheticCatalog.Item(need.ItemId)?.VendorBuyCopper is { } synthetic)
            return (new(synthetic, PriceBasis.Vendor, null, 1), ForUnits(synthetic, need.ToBuy));
        var (vendor, item, quote) = VendorRunRouting.BestOffer(_offers[need.ItemId].Where(offer => offer.Item.BundleQuantity > 0), Math.Max(1, need.ToBuy));
        if (quote is not { Cost: { } cost }) return (null, null);
        return (new(item.PriceCopper, vendor.Vendor, vendor.At, item.BundleQuantity), need.ToBuy == 0 ? 0 : cost);
    }

    static long? ForUnits(long copper, long units) => units == 0 || copper <= VendorFloorQuote.MaxSafeCopper / units ? units * copper : null;

    sealed record CraftEstimate(string Crafter, string RecipeName, long? Copper, ReagentEstimate[] Reagents);
}
