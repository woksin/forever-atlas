using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Goals.Tree;
using ForeverAtlas.Localization;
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
        if (!tradeable) return Unavailable(ItemUseKinds.Sell, BestUseNotes.SellNotTradeable());
        if (quote is null) return Unavailable(ItemUseKinds.Sell, BestUseNotes.SellNoPrice());
        if (quote.ReferenceCopper is not { } reference)
        {
            return Unavailable(ItemUseKinds.Sell, quote.AskCopper is null
                ? BestUseNotes.SellNoListings()
                : BestUseNotes.SellAskOnly(), quote.IsFixture);
        }

        return Valued(ItemUseKinds.Sell, reference, held, BestUseNotes.SellBasis(quote.ReferenceBasis, quote.Source, quote.ObservedAt), quote.IsFixture);
    }

    internal static ItemUse Vendor(VendorFloorQuote? quote, long held) => quote is null
        ? Unavailable(ItemUseKinds.Vendor, BestUseNotes.VendorNoPrice())
        : Valued(ItemUseKinds.Vendor, quote.UnitCopper, held, BestUseNotes.VendorBasis(quote.Source, quote.ObservedAt), quote.IsFixture);

    /// <summary>
    /// Selling the output, less the other reagents at their cheapest known acquisition cost, spread over the held reagent's quantity
    /// per craft (integer division, truncated toward zero). Unavailable when the output price or any other reagent cost is unknown.
    /// </summary>
    internal static ItemUse Craft(int itemId, CatalogRecipe recipe, PriceBook prices, long held, Func<int, long?>? reagentCost = null)
    {
        var output = recipe.Output;
        var made = recipe.IsObserved
            ? BestUseNotes.NumberedItem(output.ItemId, "item")
            : SyntheticCatalog.ItemName(output.ItemId) is { } name ? new(name, name) : BestUseNotes.NumberedItem(output.ItemId, "Item");
        var label = BestUseNotes.Recipe(recipe.Name, output.Quantity, made);
        ItemUse Missing(EvidenceNote reason) => new(ItemUseKinds.Craft, null, null, [label], reason, false, recipe.RecipeId, recipe.Name, output.ItemId);

        var perCraft = recipe.Reagents.Where(reagent => reagent.ItemId == itemId).Sum(reagent => reagent.Quantity);
        if (perCraft <= 0) return Missing(BestUseNotes.RecipeDoesNotUseItem());
        if (SyntheticCatalog.Item(output.ItemId)?.IsTradeable == false) return Missing(BestUseNotes.CraftedNotTradeable());
        if (prices.Quote(output.ItemId) is not { ReferenceCopper: { } outputUnit } quote)
        {
            return Missing(BestUseNotes.CraftedPriceMissing(made));
        }

        long others = 0;
        try
        {
            foreach (var reagent in recipe.Reagents.Where(reagent => reagent.ItemId != itemId))
            {
                var acquisition = reagentCost is null ? prices.Acquisition(reagent.ItemId).Copper : reagentCost(reagent.ItemId);
                if (acquisition is not { } cost)
                {
                    return Missing(BestUseNotes.ReagentCostMissing(reagent.ItemId));
                }

                others = checked(others + cost * reagent.Quantity);
            }

            var net = checked(outputUnit * output.Quantity - others);
            var unit = net / perCraft;
            var basis = BestUseNotes.CraftBasis(recipe.Name, output.Quantity, made, outputUnit, quote.Source, quote.ObservedAt, others, perCraft);
            return Valued(ItemUseKinds.Craft, unit, held, basis, quote.IsFixture) with
            {
                RecipeId = recipe.RecipeId, RecipeName = recipe.Name, OutputItemId = output.ItemId
            };
        }
        catch (OverflowException)
        {
            return Missing(BestUseNotes.ValueTooLarge());
        }
    }

    /// <summary>
    /// Keeping for a goal has no copper value: it is listed with the goals that ask for the item, or as unavailable when none does.
    /// </summary>
    internal static ItemUse Goal(int itemId, IEnumerable<AccountGoal> goals, long held)
    {
        var asking = goals.Where(goal => goal.MarkedDoneAt is null && goal.Target is { Measure: GoalMeasure.ItemsHeld } target && target.ItemId == itemId).ToArray();
        if (asking.Length == 0) return Unavailable(ItemUseKinds.Goal, BestUseNotes.NoGoal());

        var needed = asking.Select((goal, index) => BestUseNotes.Goal(index == 0, goal.Name, $"{goal.Target.Amount}", held)).ToArray();
        return new(ItemUseKinds.Goal, null, null, needed, BestUseNotes.GoalHasNoCopper(), false);
    }

    /// <summary>Valued uses first, best value per unit first; uses without a value follow in a fixed order.</summary>
    internal static ItemUse[] Rank(IEnumerable<ItemUse> uses) => [.. uses
        .OrderBy(use => use.UnitCopper is null)
        .ThenByDescending(use => use.UnitCopper ?? 0)
        .ThenBy(use => use.Kind, StringComparer.Ordinal)
        .ThenBy(use => use.RecipeId ?? 0)];

    static ItemUse Valued(string kind, long unit, long held, EvidenceNote basis, bool isFixture) =>
        new(kind, unit, Total(unit, held), [basis], null, isFixture);

    static ItemUse Unavailable(string kind, EvidenceNote reason, bool isFixture = false) => new(kind, null, null, [], reason, isFixture);

    static long? Total(long unit, long held) =>
        held > 0 && unit >= 0 && unit <= VendorFloorQuote.MaxSafeCopper / held ? unit * held
        : held > 0 && unit < 0 && unit >= -VendorFloorQuote.MaxSafeCopper / held ? unit * held : null;
}
