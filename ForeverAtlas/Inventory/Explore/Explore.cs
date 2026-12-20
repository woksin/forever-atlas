using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.Holdings.Search;
using ForeverAtlas.Inventory.ItemCatalog;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Professions.Catalog;
using ForeverAtlas.Professions.Recipes.Observing;
using ForeverAtlas.Workspaces;
using Workspace = ForeverAtlas.Workspaces.Workspace.Listing.Workspace;

namespace ForeverAtlas.Inventory.Explore;

public enum ExplorerQuality
{
    Unknown = -1,
    Poor,
    Common,
    Uncommon,
    Rare,
    Epic,
    Legendary,
    Artifact,
    Heirloom
}

public record ExplorerHolding(
    CharacterId CharacterId,
    string CharacterName,
    int ItemId,
    string? Name,
    string Location,
    long Quantity,
    string Knowledge,
    DateTimeOffset? ObservedAt,
    ExplorerQuality Quality,
    int? ClassId,
    int? SubclassId,
    int? RequiredLevel,
    string? EquipSlot,
    long BoundQuantity,
    long UnboundQuantity,
    bool UsedInObservedRecipes,
    long? VendorSellCopper,
    long? AuctionId);

/// <summary>A bounded collection of observed holdings, not an estimate of their value.</summary>
[ReadModel]
public record ExplorerHoldings(ExplorerHolding[] Cards, bool IsCapped, string[] MailUnobservedFor, string? MailGapNote)
{
    public static async Task<ExplorerHoldings?> HoldingsForExplorer(WorkspaceId workspaceId, IReadModels models, AccountSnapshots snapshots)
    {
        if (workspaceId is null || workspaceId == WorkspaceId.NotSet) return null;
        var workspace = await models.GetInstanceById<Workspace>(workspaceId.Value);
        if (workspace is null || workspace.Id != workspaceId) return null;

        // Use the same holding source as InventoryForWorkspace, before its table paging and filters.
        var snapshot = await snapshots.Read(workspaceId, models);
        var items = await models.Current<ItemInfo>(item => item.WorkspaceId == workspaceId);
        var recipes = await ObservedRecipeCatalog.ObservedCatalogForWorkspace(workspaceId, models);
        var reagents = recipes.SelectMany(recipe => recipe.Latest.Recipe.Reagents ?? [])
            .Where(reagent => reagent.ItemId is > 0 && reagent.Count is > 0)
            .Select(reagent => reagent.ItemId!.Value)
            .ToHashSet();
        return ExplorerCards.Calculate(snapshot, items.Select(item => item.Observation), reagents, workspace.IsDemo || snapshot.IsDemo);
    }
}

static class ExplorerCards
{
    internal static ExplorerHoldings Calculate(
        AccountSnapshot snapshot, IEnumerable<ItemInfoObservation> items, IReadOnlySet<int> reagents, bool isDemo = false)
    {
        const int maxCards = 5_000;
        var mailUnobservedFor = snapshot.Characters.Where(character =>
                Knowledge.Of(character.Mail?.Completeness, character.Mail?.ObservedAt, snapshot.Now) == Knowledge.Unknown)
            .Select(character => character.Name.Value).ToArray();
        var holdings = snapshot.Holdings.Where(ExplorerLocation).Take(maxCards + 1).ToArray();
        var itemIds = holdings.Take(maxCards).Select(holding => holding.ItemId).ToHashSet();
        var catalog = items.Where(item => itemIds.Contains(item.ItemId)).GroupBy(item => item.ItemId)
            .ToDictionary(group => group.Key, group => group.MaxBy(item => item.ObservedAt)!);
        var cards = holdings.Take(maxCards).Select(holding =>
            CardFor(holding, catalog.GetValueOrDefault(holding.ItemId), reagents.Contains(holding.ItemId), isDemo)).ToArray();
        return new(cards, holdings.Length > maxCards, mailUnobservedFor, mailUnobservedFor.Length > 0 ? InventoryOverview.MailGap : null);
    }

    static bool ExplorerLocation(Holding holding) => holding.Location switch
    {
        InventoryLocation.Bags or InventoryLocation.Bank or InventoryLocation.AuctionListing => true,
        InventoryLocation.Mail => holding.Knowledge != Knowledge.Unknown,
        _ => false
    };

    static ExplorerHolding CardFor(Holding holding, ItemInfoObservation? item, bool usedInObservedRecipes, bool isDemo) => new(
        holding.CharacterId, holding.CharacterName, holding.ItemId,
        item?.Name ?? (isDemo ? SyntheticCatalog.ItemName(holding.ItemId) : null),
        holding.Location, holding.Quantity, holding.Knowledge, holding.ObservedAt,
        item?.Quality is >= (int)ExplorerQuality.Poor and <= (int)ExplorerQuality.Heirloom
            ? (ExplorerQuality)item.Quality.Value : ExplorerQuality.Unknown,
        item?.ClassId, item?.SubclassId, item?.RequiredLevel, item?.EquipSlot, holding.BoundQuantity, holding.UnboundQuantity,
        usedInObservedRecipes, item?.VendorSellCopper, holding.AuctionId);
}
