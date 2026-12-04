namespace ForeverAtlas.Professions.Catalog;

/// <summary>
/// Bottom-up cheapest route through the recipe graph (spec §12.3): buy, use owned stock or craft the intermediate.
/// The search is bounded and refuses cycles, so a loop of recipes can never produce a free item.
/// Cooldown recipes are not used as intermediates because they cannot be repeated freely.
/// </summary>
public class CraftCosting(PriceBook prices)
{
    const int MaxDepth = 8;

    readonly Dictionary<int, ItemCost> _resolved = [];

    public PriceBook Prices => prices;

    public ItemCost Cheapest(int itemId) => Cheapest(itemId, []);

    /// <summary>
    /// Cost of the reagents of one craft; null when any reagent has no known cost.
    /// </summary>
    public decimal? CostOf(CatalogRecipe recipe) => CostOf(recipe, []);

    /// <summary>
    /// Adds the raw materials that the cheapest route needs for a quantity of an item.
    /// </summary>
    public void AddRawMaterials(int itemId, decimal quantity, IDictionary<int, decimal> materials)
    {
        var cost = Cheapest(itemId);
        if (cost.ViaRecipeId is { } recipeId && SyntheticCatalog.Recipe(recipeId) is { } recipe)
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

    ItemCost Cheapest(int itemId, HashSet<int> visiting)
    {
        if (_resolved.TryGetValue(itemId, out var known))
        {
            return known;
        }

        var acquisition = prices.Acquisition(itemId);
        var best = acquisition.Copper is null ? ItemCost.Unknown : new ItemCost(acquisition.Copper, acquisition.Basis);
        if (visiting.Count >= MaxDepth || !visiting.Add(itemId))
        {
            // Part of a cycle or too deep: answer without crafting and do not remember the partial answer.
            return best;
        }

        foreach (var recipe in SyntheticCatalog.RecipesProducing(itemId).Where(recipe => recipe.CooldownGroup is null))
        {
            if (CostOf(recipe, visiting) is { } craftCost)
            {
                var unit = craftCost / recipe.Output.Quantity;
                // On a tie with owned stock valued at its floor, crafting wins: owned stock is finite.
                if (best.UnitCopper is null || unit < best.UnitCopper || (unit == best.UnitCopper && best.Basis == PriceBasis.OwnedFloor))
                {
                    best = new(unit, PriceBasis.Craft, recipe.RecipeId);
                }
            }
        }

        visiting.Remove(itemId);
        if (visiting.Count == 0)
        {
            _resolved[itemId] = best;
        }

        return best;
    }

    decimal? CostOf(CatalogRecipe recipe, HashSet<int> visiting)
    {
        var total = 0m;
        foreach (var reagent in recipe.Reagents)
        {
            if (Cheapest(reagent.ItemId, visiting).UnitCopper is not { } unit)
            {
                return null;
            }

            total += unit * reagent.Quantity;
        }

        return total;
    }
}
