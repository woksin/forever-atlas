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
        var held = snapshot.AvailableTotals().GetValueOrDefault(itemId);
        var result = await HeldUsesEvidence.Read(workspace, snapshot, marketKey.Trim(), new Dictionary<int, long> { [itemId] = held }, models, priceLookups, vendorPrices);
        return result[0];
    }
}

internal static class HeldUsesEvidence
{
    internal static async Task<HeldItemUses[]> Read(
        WorkspaceContents workspace, AccountSnapshot snapshot, string key, IReadOnlyDictionary<int, long> held,
        IReadModels models, IEnumerable<IItemPriceLookup> priceLookups, IVendorPriceLookup vendorPrices)
    {
        if (held.Count == 0) return [];
        var state = await ProfessionState.Load(workspace.Id, snapshot, models);
        var recipes = state.Catalog.Recipes
            .Where(recipe => (recipe.IsObserved || workspace.IsDemo) && recipe.HasKnownReagents && recipe.Output is { ItemId: > 0, Quantity: > 0 } &&
                recipe.Reagents.Any(reagent => held.ContainsKey(reagent.ItemId)))
            .ToArray();
        var related = recipes.SelectMany(recipe => recipe.Reagents.Select(reagent => reagent.ItemId).Append(recipe.Output.ItemId)).Union(held.Keys);
        var prices = await PriceBook.Load(priceLookups, key, snapshot.AvailableTotals(), related, workspace.Id);
        var floors = await WorkshopVendorFloors.Load(workspace.Id, held.Keys, models, vendorPrices);
        var goals = (await models.GetInstanceById<GoalTree>(workspace.Id.Value))?.Goals ?? [];
        var recipesByItem = recipes.SelectMany(recipe => recipe.Reagents.Select(reagent => reagent.ItemId).Distinct(), (recipe, item) => (recipe, item))
            .ToLookup(pair => pair.item, pair => pair.recipe);
        return [.. held.Select(item => ForItem(item.Key, item.Value, workspace.IsDemo, key, prices, floors.GetValueOrDefault(item.Key), goals, recipesByItem[item.Key]))];
    }

    static HeldItemUses ForItem(int itemId, long held, bool isDemo, string key, PriceBook prices, VendorFloorQuote? floor,
        AccountGoal[] goals, IEnumerable<CatalogRecipe> recipes)
    {
        var uses = new List<ItemUse>
        {
            ItemUses.Sell(prices.Quote(itemId), SyntheticCatalog.Item(itemId)?.IsTradeable != false, held),
            ItemUses.Vendor(floor, held),
            ItemUses.Goal(itemId, goals, held)
        };
        uses.AddRange(recipes.Select(recipe => ItemUses.Craft(itemId, recipe, prices, held)));
        return new(itemId, held, isDemo, key, ItemUses.Rank(uses));
    }
}
