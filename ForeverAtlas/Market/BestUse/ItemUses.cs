using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Goals.Tree;
using ForeverAtlas.Professions.Catalog;

namespace ForeverAtlas.Market.BestUse;

/// <summary>
/// The value of each use of one held item, per unit, from observed prices and recipes. Pure: callers pass what was observed.
/// Auction values are the observed reference price (gross, not a realised sale); a missing observation makes the use unavailable.
/// </summary>
internal static class ItemUses
{
    internal static ItemUse Sell(ItemPriceQuote? quote, bool tradeable, long held)
    {
        if (!tradeable) return Unavailable(ItemUseKinds.Sell, "This item cannot be sold at auction.");
        if (quote is null) return Unavailable(ItemUseKinds.Sell, "No price has been observed for this item in this market.");
        if (quote.ReferenceCopper is not { } reference)
        {
            return Unavailable(ItemUseKinds.Sell, quote.AskCopper is null
                ? "The market scan has no listings to value this item from."
                : "Only a current ask was observed; there is no supported reference price to value a sale.", quote.IsFixture);
        }

        return Valued(ItemUseKinds.Sell, reference, held, $"Auction reference ({quote.ReferenceBasis ?? "observed price"}) from {quote.Source}{Observed(quote.ObservedAt)}", quote.IsFixture);
    }

    internal static ItemUse Vendor(VendorFloorQuote? quote, long held) => quote is null
        ? Unavailable(ItemUseKinds.Vendor, "No vendor sell price has been observed for this item.")
        : Valued(ItemUseKinds.Vendor, quote.UnitCopper, held, $"Vendor sell price from {quote.Source}{Observed(quote.ObservedAt)}", quote.IsFixture);

    /// <summary>
    /// Selling the output, less the other reagents at their cheapest known acquisition cost, spread over the held reagent's quantity
    /// per craft (integer division, truncated toward zero). Unavailable when the output price or any other reagent cost is unknown.
    /// </summary>
    internal static ItemUse Craft(int itemId, CatalogRecipe recipe, PriceBook prices, long held, Func<int, long?>? reagentCost = null)
    {
        var output = recipe.Output;
        var outputName = recipe.IsObserved ? $"item #{output.ItemId}" : SyntheticCatalog.ItemLabel(output.ItemId);
        var label = $"{recipe.Name} → {output.Quantity} × {outputName}";
        ItemUse Missing(string reason) => new(ItemUseKinds.Craft, null, null, label, reason, false, recipe.RecipeId, recipe.Name, output.ItemId);

        var perCraft = recipe.Reagents.Where(reagent => reagent.ItemId == itemId).Sum(reagent => reagent.Quantity);
        if (perCraft <= 0) return Missing("The recipe does not use this item.");
        if (SyntheticCatalog.Item(output.ItemId)?.IsTradeable == false) return Missing("The crafted item cannot be sold at auction.");
        if (prices.Quote(output.ItemId) is not { ReferenceCopper: { } outputUnit } quote)
        {
            return Missing($"No price has been observed for the crafted {outputName} in this market.");
        }

        long others = 0;
        try
        {
            foreach (var reagent in recipe.Reagents.Where(reagent => reagent.ItemId != itemId))
            {
                var acquisition = reagentCost is null ? prices.Acquisition(reagent.ItemId).Copper : reagentCost(reagent.ItemId);
                if (acquisition is not { } cost)
                {
                    return Missing($"No cost is known for the other reagent item #{reagent.ItemId}.");
                }

                others = checked(others + cost * reagent.Quantity);
            }

            var net = checked(outputUnit * output.Quantity - others);
            var unit = net / perCraft;
            var basis = $"Craft {recipe.Name}: {output.Quantity} × {outputName} sells at {outputUnit} copper each (auction reference, {quote.Source}{Observed(quote.ObservedAt)})" +
                $"{(others > 0 ? $", less {others} copper of other reagents at their cheapest known cost" : "")}; uses {perCraft} per craft";
            return Valued(ItemUseKinds.Craft, unit, held, basis, quote.IsFixture) with
            {
                RecipeId = recipe.RecipeId, RecipeName = recipe.Name, OutputItemId = output.ItemId
            };
        }
        catch (OverflowException)
        {
            return Missing("The value is too large to represent.");
        }
    }

    /// <summary>
    /// Keeping for a goal has no copper value: it is listed with the goals that ask for the item, or as unavailable when none does.
    /// </summary>
    internal static ItemUse Goal(int itemId, IEnumerable<AccountGoal> goals, long held)
    {
        var asking = goals.Where(goal => goal.MarkedDoneAt is null && goal.Target is { Measure: GoalMeasure.ItemsHeld } target && target.ItemId == itemId).ToArray();
        if (asking.Length == 0) return Unavailable(ItemUseKinds.Goal, "No open goal asks for this item.");

        var named = string.Join("; ", asking.Select(goal => $"{goal.Name} (needs {goal.Target.Amount}, held {held})"));
        return new(ItemUseKinds.Goal, null, null, $"Needed by {named}", "A goal has no copper value; keeping the item serves it.", false);
    }

    /// <summary>Valued uses first, best value per unit first; uses without a value follow in a fixed order.</summary>
    internal static ItemUse[] Rank(IEnumerable<ItemUse> uses) => [.. uses
        .OrderBy(use => use.UnitCopper is null)
        .ThenByDescending(use => use.UnitCopper ?? 0)
        .ThenBy(use => use.Kind, StringComparer.Ordinal)
        .ThenBy(use => use.RecipeId ?? 0)];

    static ItemUse Valued(string kind, long unit, long held, string basis, bool isFixture) =>
        new(kind, unit, Total(unit, held), basis, null, isFixture);

    static ItemUse Unavailable(string kind, string reason, bool isFixture = false) => new(kind, null, null, "", reason, isFixture);

    static long? Total(long unit, long held) =>
        held > 0 && unit >= 0 && unit <= VendorFloorQuote.MaxSafeCopper / held ? unit * held
        : held > 0 && unit < 0 && unit >= -VendorFloorQuote.MaxSafeCopper / held ? unit * held : null;

    static string Observed(DateTimeOffset? at) => at is { } value ? $", observed {value:u}" : "";
}
