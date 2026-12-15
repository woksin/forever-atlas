using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Goals.Tree;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Professions.Catalog;
using ForeverAtlas.Professions.Matrix;
using ForeverAtlas.Workshop;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Market.BestUse;

/// <summary>
/// The uses of one held item compared from observed prices and known recipes, best first. The held quantity is what the
/// workspace's own characters have available (bags, bank and counted mail). Read-only: nothing is posted, crafted or sold.
/// </summary>
[ReadModel]
public record HeldItemUses(int ItemId, long HeldQuantity, bool IsDemo, string MarketKey, ItemUse[] Uses)
{
    public static async Task<HeldItemUses?> UsesOfHeldItem(
        WorkspaceId workspaceId, string marketKey, int itemId, IReadModels models, TimeProvider clock,
        IEnumerable<IItemPriceLookup> priceLookups, IVendorPriceLookup vendorPrices)
    {
        if (workspaceId is null || workspaceId == WorkspaceId.NotSet || itemId <= 0 || string.IsNullOrWhiteSpace(marketKey)) return null;
        if (await models.GetInstanceById<WorkspaceContents>(workspaceId.Value) is not { IsDeleted: false } workspace) return null;

        var snapshot = await AccountSnapshot.Load(workspaceId, models, clock);
        var state = await ProfessionState.Load(workspaceId, snapshot, models);
        var held = snapshot.AvailableTotals().GetValueOrDefault(itemId);
        var recipes = state.Catalog.Recipes
            .Where(recipe => (recipe.IsObserved || workspace.IsDemo) && recipe.HasKnownReagents && recipe.Output is { ItemId: > 0, Quantity: > 0 } &&
                recipe.Reagents.Any(reagent => reagent.ItemId == itemId))
            .ToArray();
        var related = recipes.SelectMany(recipe => recipe.Reagents.Select(reagent => reagent.ItemId).Append(recipe.Output.ItemId)).Append(itemId).Distinct().ToArray();
        var key = marketKey.Trim();
        var prices = await PriceBook.Load(priceLookups, key, snapshot.AvailableTotals(), related, workspaceId);
        var floor = (await WorkshopVendorFloors.Load(workspaceId, [itemId], models, vendorPrices)).GetValueOrDefault(itemId);
        var goals = (await models.GetInstanceById<GoalTree>(workspaceId.Value))?.Goals ?? [];

        var uses = new List<ItemUse>
        {
            ItemUses.Sell(prices.Quote(itemId), SyntheticCatalog.Item(itemId)?.IsTradeable != false, held),
            ItemUses.Vendor(floor, held),
            ItemUses.Goal(itemId, goals, held)
        };
        uses.AddRange(recipes.Select(recipe => ItemUses.Craft(itemId, recipe, prices, held)));
        return new(itemId, held, workspace.IsDemo, key, ItemUses.Rank(uses));
    }
}
