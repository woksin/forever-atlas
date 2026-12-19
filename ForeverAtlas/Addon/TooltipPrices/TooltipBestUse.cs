// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json.Serialization;
using ForeverAtlas.Addon.Export;
using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Goals.Tree;
using ForeverAtlas.Market.BestUse;
using ForeverAtlas.Professions.Catalog;

namespace ForeverAtlas.Addon.TooltipPrices;

internal sealed record TooltipBestUse(
    string Kind,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? RecipeName = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] long? GainCopper = null)
{
    const int MaximumNameLength = 120;

    internal static TooltipBestUse? Select(int itemId, long held, IEnumerable<CatalogRecipe> recipes, PriceBook prices,
        VendorFloorQuote? floor, IEnumerable<AccountGoal> goals)
    {
        if (held <= 0) return null;

        var sell = ItemUses.Sell(prices.Quote(itemId), SyntheticCatalog.Item(itemId)?.IsTradeable != false, held);
        var vendor = ItemUses.Vendor(floor, held);
        var craft = recipes.Select(recipe => ItemUses.Craft(itemId, recipe, prices, held, reagent => prices.Quote(reagent)?.AskCopper));
        var top = ItemUses.Rank(craft.Append(sell).Append(vendor)).FirstOrDefault(use => use.UnitCopper is not null && !use.IsFixture);
        if (top is null) return ItemUses.Goal(itemId, goals, held).Basis.Length > 0 ? new("keep-for-goal") : null;
        if (top.Kind != ItemUseKinds.Craft) return new(top.Kind);
        return top.UnitCopper is { } value && sell.UnitCopper is { } baseline
            ? CraftVerdict(top.RecipeName, value - baseline)
            : null;
    }

    static TooltipBestUse? CraftVerdict(string? recipeName, long gain)
    {
        if (gain <= 0) return new(ItemUseKinds.Sell);
        if (gain > VendorFloorQuote.MaxSafeCopper || recipeName is null) return null;

        var name = AddonExportScope.Clean(recipeName.Replace('\r', ' ').Replace('\n', ' ').Replace('\u2028', ' ').Replace('\u2029', ' '));
        return AddonExportScope.Fits(name, MaximumNameLength) ? new(ItemUseKinds.Craft, name, gain) : null;
    }
}
