using ForeverAtlas.Economy.Pricing;

namespace ForeverAtlas.Professions.Catalog;

internal sealed record DirectReagentNeed(int ItemId, string? Name, long Needed, long Held)
{
    internal long ToBuy => Needed - Held;
}

/// <summary>
/// Bottom-up cheapest route through the recipe graph (spec §12.3): buy, use owned stock or craft the intermediate.
/// The search is bounded and refuses cycles, so a loop of recipes can never produce a free item.
/// Cooldown recipes are not used as intermediates because they cannot be repeated freely.
/// </summary>
public class CraftCosting(PriceBook prices, IRecipeLookup recipes)
{
    public CraftCosting(PriceBook prices) : this(prices, RecipeLookup.Fixtures) { }

    const int MaxDepth = 8;
    const int MaxRouteCandidates = 4096;

    readonly Dictionary<int, ItemCost> _resolved = [];

    public PriceBook Prices => prices;

    public ItemCost Cheapest(int itemId) => Cheapest(itemId, new());

    /// <summary>
    /// Cost of the reagents of one craft; null when any reagent has no known cost.
    /// </summary>
    public decimal? CostOf(CatalogRecipe recipe) => CostOf(recipe, new());

    /// <summary>Compare cash outlay for whole crafts without expanding intermediates or allocating stock to other rows.</summary>
    internal static (long? Copper, T[] Reagents) CostDirect<T>(CatalogRecipe recipe, long quantity, IReadOnlyDictionary<int, long> holdings,
        Func<DirectReagentNeed, (T Reagent, long? Copper)> priceRemainder)
    {
        if (!recipe.HasKnownReagents || recipe.Output.Quantity <= 0 || quantity <= 0) return (null, []);

        var crafts = (quantity - 1) / recipe.Output.Quantity + 1;
        var estimates = recipe.Reagents.GroupBy(reagent => reagent.ItemId).Select(group =>
        {
            var needed = crafts * group.Sum(reagent => (long)reagent.Quantity);
            var held = Math.Clamp(holdings.GetValueOrDefault(group.Key), 0, needed);
            return priceRemainder(new(group.Key, group.First().Name, needed, held));
        }).ToArray();
        return (SumDirect(estimates.Select(line => line.Copper)), [.. estimates.Select(line => line.Reagent)]);
    }

    static long? SumDirect(IEnumerable<long?> totals)
    {
        long total = 0;
        foreach (var cost in totals)
        {
            if (cost is not { } copper || copper > VendorFloorQuote.MaxSafeCopper - total) return null;
            total += copper;
        }
        return total;
    }

    /// <summary>
    /// Adds the raw materials that the cheapest route needs for a quantity of an item.
    /// </summary>
    public void AddRawMaterials(int itemId, decimal quantity, IDictionary<int, decimal> materials)
    {
        var cost = Cheapest(itemId);
        if (cost.ViaRecipeId is { } recipeId && recipes.Find(recipeId) is { } recipe)
        {
            var crafts = quantity / recipe.Output.Quantity;
            foreach (var reagent in recipe.Reagents)
            {
                AddRawMaterials(reagent.ItemId, crafts * reagent.Quantity, materials);
            }

            return;
        }

        materials[itemId] = materials.TryGetValue(itemId, out var current) ? current + quantity : quantity;
    }

    ItemCost Cheapest(int itemId, RouteSearch search)
    {
        if (!search.Visiting.Contains(itemId) && _resolved.TryGetValue(itemId, out var known))
        {
            return known;
        }

        var acquisition = prices.Acquisition(itemId);
        var best = acquisition.Copper is null ? ItemCost.Unknown : new ItemCost(acquisition.Copper, acquisition.Basis);
        if (search.Visiting.Count >= MaxDepth || !search.Visiting.Add(itemId))
        {
            // Part of a cycle or too deep: answer without crafting and do not remember the partial answer.
            return best;
        }

        foreach (var recipe in recipes.Producing(itemId).Where(recipe => recipe.CooldownGroup is null))
        {
            if (search.Remaining-- <= 0)
            {
                break;
            }

            if (CostOf(recipe, search) is { } craftCost)
            {
                var unit = craftCost / recipe.Output.Quantity;
                // On a tie with owned stock valued at its floor, crafting wins: owned stock is finite.
                if (best.UnitCopper is null || unit < best.UnitCopper || (unit == best.UnitCopper && best.Basis == PriceBasis.OwnedFloor))
                {
                    best = new(unit, PriceBasis.Craft, recipe.RecipeId);
                }
            }
        }

        search.Visiting.Remove(itemId);
        if (search.Visiting.Count == 0)
        {
            _resolved[itemId] = best;
        }

        return best;
    }

    decimal? CostOf(CatalogRecipe recipe, RouteSearch search)
    {
        if (!recipe.HasKnownReagents)
        {
            return null;
        }

        var total = 0m;
        foreach (var reagent in recipe.Reagents)
        {
            if (Cheapest(reagent.ItemId, search).UnitCopper is not { } unit)
            {
                return null;
            }

            total += unit * reagent.Quantity;
            if (total > long.MaxValue)
            {
                return null;
            }
        }

        return total;
    }

    sealed class RouteSearch
    {
        internal HashSet<int> Visiting { get; } = [];

        internal int Remaining { get; set; } = MaxRouteCandidates;
    }
}
