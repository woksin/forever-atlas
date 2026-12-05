using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.Restock.Listing;
using ForeverAtlas.Inventory.Restock.Templates;
using ForeverAtlas.Inventory.Restock.Templates.Listing;
using ForeverAtlas.Market.Selling.Preferences;
using ForeverAtlas.Workshop.Production.Listing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Inventory.Stock.Claims;

internal sealed record StockIntent(int[] Keep, IEnumerable<RestockProfile> Restock, IEnumerable<SavedPlan> Plans);

/// <summary>Read workspace evidence once and compose the same item balance for the query and both market lists.</summary>
internal sealed class StockBalances(StockHoldings holdings, StockClaimSources claims)
{
    internal static async Task<StockBalances> Load(WorkspaceContents workspace, AccountSnapshot snapshot, IReadModels models)
    {
        var characters = snapshot.Characters.Where(character => character.IsDemo == workspace.IsDemo).ToArray();
        var workspaceId = workspace.Id;
        var keep = (await SellPreferences.Load(workspaceId, models)).KeepItemIds;
        var templates = await RestockTemplateBook.Load(workspaceId, models);
        var profiles = await models.Current<RestockProfile>(profile => profile.WorkspaceId == workspaceId);
        var restock = EffectiveRestock.Apply(templates, characters, profiles);
        var plans = await models.Current<SavedPlan>(plan => plan.WorkspaceId == workspaceId && !plan.IsArchived);
        return await Load(workspaceId, snapshot with { Characters = characters }, new(keep, restock, plans), models);
    }

    internal static async Task<StockBalances> Load(WorkspaceId workspaceId, AccountSnapshot snapshot, StockIntent intent, IReadModels models) =>
        new(new StockHoldings(snapshot), await StockClaimSources.Load(workspaceId, snapshot, intent, models));

    internal IReadOnlyDictionary<int, StockPosition> PositionsFor(IEnumerable<int> itemIds) =>
        itemIds.Distinct().ToDictionary(itemId => itemId, itemId =>
            Position(holdings.BagsAndBank(itemId), claims.ForItem(itemId).ToArray(), claims.IsKeepListed(itemId)));

    internal ItemStock ForItem(WorkspaceId workspaceId, int itemId, bool isDemo)
    {
        var sections = holdings.BagsAndBank(itemId);
        var itemClaims = claims.ForItem(itemId).ToArray();
        return new(workspaceId, itemId, isDemo, Position(sections, itemClaims, claims.IsKeepListed(itemId)),
            [.. sections, .. holdings.Elsewhere(itemId)], itemClaims);
    }

    static StockPosition Position(StockObservation[] sections, StockClaim[] itemClaims, bool isKeepListed)
    {
        var counted = itemClaims.Sum(claim => claim.CountedQuantity);
        var observed = sections.Where(StockHoldings.HasDatedQuantity).ToArray();
        if (observed.Length == 0) return new(null, counted, null, null, null, null, true, itemClaims.Length > 0, isKeepListed);

        var held = observed.Sum(section => section.Quantity!.Value);
        var fresh = observed.Where(StockHoldings.IsFresh).Sum(section => section.Quantity!.Value);
        var complete = observed.Length == sections.Length && sections.All(StockHoldings.IsComplete);
        var unknownQuestNeed = itemClaims.Any(claim => claim.Source == "questNeed" && claim.Quantity is null);
        var estimated = unknownQuestNeed || !complete || observed.Any(section => !StockHoldings.IsFresh(section));
        return new(held, counted, unknownQuestNeed ? null : Surplus(fresh, counted), complete && !unknownQuestNeed ? Surplus(held, counted) : null,
            unknownQuestNeed ? null : Surplus(counted, held), unknownQuestNeed ? null : Surplus(counted, fresh), estimated, itemClaims.Length > 0, isKeepListed);
    }

    static long Surplus(long available, long needed) => Math.Max(0, available - needed);
}
EOF