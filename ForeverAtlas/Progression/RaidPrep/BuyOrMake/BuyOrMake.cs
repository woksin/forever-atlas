using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.Restock.Substitutions;
using ForeverAtlas.Inventory.Restock.Substitutions.Listing;
using ForeverAtlas.Market;
using ForeverAtlas.Market.Auctions.Monitoring;
using ForeverAtlas.Professions.Catalog;
using ForeverAtlas.Professions.Matrix;
using ForeverAtlas.Progression.RaidPrep.PlanChecking;
using ForeverAtlas.Workshop.Crafting.VendorSightings;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Progression.RaidPrep.BuyOrMake;

/// <summary>Independent buy-or-make estimates for an assigned raid prep checklist.</summary>
[ReadModel]
public record RaidPrepComparison(bool IsDemo, BuyOrMakeRow[] Items)
{
    // The sum of the maximum number of checklist item rows at the maximum per-row quantity.
    const int MaximumQuantity = 50_000_000;

    public static async Task<RaidPrepComparison?> CompareRaidPrepCosts(WorkspaceId workspaceId, RaidPrepAssignmentId assignmentId,
        int? itemId, int? quantity, IReadModels models, TimeProvider clock, IItemPriceLookup priceLookup)
    {
        if (workspaceId is null || workspaceId == WorkspaceId.NotSet || assignmentId is null || !ValidOverride(itemId, quantity)) return null;
        if (await RaidPrepPlanCheck.FindAssignment(workspaceId, assignmentId, models) is not { } selection) return null;
        var (workspace, assignment) = selection;
        var snapshot = OwnCharacters(await AccountSnapshot.Load(workspaceId, models, clock), workspace);
        if (snapshot.Characters.FirstOrDefault(character => character.Id == assignment.CharacterId) is not { } assigned) return null;
        var market = assigned.ConflictingRuleset is null ? OwnAuction.MarketOf(assigned) : null;

        var groupBook = await models.GetInstanceById<ConsumableGroupBook>(workspaceId.Value);
        var targets = Targets(assignment, groupBook?.Groups ?? []).Where(target => itemId is null || target.ItemId == itemId).ToArray();
        if (targets.Length == 0) return new(workspace.IsDemo, []);
        var state = await ProfessionState.Load(workspaceId, snapshot, models);
        ComparisonCandidate[] candidates = [.. targets.Select(target => new ComparisonCandidate(target.ItemId, target.Name,
            quantity ?? target.Quantity, BuyOrMakePricing.RecipesFor(target.ItemId, state, workspace.IsDemo)))
            .Where(candidate => candidate.Recipes.Length > 0)];
        if (candidates.Length == 0) return new(workspace.IsDemo, []);
        var quotes = await QuotesFor(candidates, market, workspace, priceLookup);
        var merchants = await MerchantsInMarket(market, snapshot, workspace, models);
        var pricing = new BuyOrMakePricing(quotes, snapshot.AvailableTotals(), merchants, workspace.IsDemo);
        return new(workspace.IsDemo, [.. candidates.Select(pricing.Compare)]);
    }

    static bool ValidOverride(int? itemId, int? quantity) =>
        itemId is null ? quantity is null : itemId > 0 && quantity is >= 1 and <= MaximumQuantity;

    static async Task<Dictionary<int, ComparisonPrice>> QuotesFor(ComparisonCandidate[] candidates, MarketKey? market,
        WorkspaceContents workspace, IItemPriceLookup prices)
    {
        if (market is null) return [];
        var ids = candidates.SelectMany(candidate => candidate.Recipes.SelectMany(recipe => recipe.Recipe.Reagents)
            .Select(reagent => reagent.ItemId).Append(candidate.ItemId)).Distinct().ToArray();
        return BuyOrMakePricing.Asks(await prices.GetQuotes(market.Value, ids, workspace.Id), workspace.IsDemo);
    }

    static async Task<RecipeVendorSnapshot[]> MerchantsInMarket(MarketKey? market, AccountSnapshot snapshot, WorkspaceContents workspace, IReadModels models)
    {
        if (market is null || workspace.IsDemo) return [];
        var sellers = snapshot.Characters.Where(character => character.ConflictingRuleset is null && OwnAuction.MarketOf(character) == market)
            .Select(character => character.Id).ToHashSet();
        var sightings = await models.Current<CharacterRecipeVendorSightings>(row => row.WorkspaceId == workspace.Id);
        return [.. sightings.Where(row => sellers.Contains(row.Id)).SelectMany(row => row.Evidence.Merchants ?? [])
            .OrderByDescending(vendor => vendor.At).DistinctBy(vendor => vendor.Key)];
    }

    static AccountSnapshot OwnCharacters(AccountSnapshot snapshot, WorkspaceContents workspace)
    {
        var characters = snapshot.Characters.Where(character => character.IsDemo == workspace.IsDemo &&
            WorkspaceContents.OwnsCharacter(workspace, character.Id)).ToArray();
        var ids = characters.Select(character => character.Id).ToHashSet();
        return snapshot with { Characters = characters, Holdings = [.. snapshot.Holdings.Where(holding => ids.Contains(holding.CharacterId))] };
    }

    static IEnumerable<(int ItemId, string? Name, long Quantity)> Targets(RaidPrepAssignment assignment, ConsumableGroup[] groups)
    {
        var names = assignment.Items.GroupBy(item => item.ItemId).ToDictionary(rows => rows.Key, rows => rows.First().ItemName);
        return RaidPrepPlanCheck.Requirements(assignment.Items, new GroupTargets(groups))
            .SelectMany(requirement => requirement.StockItemIds.Select(id => (Id: id, Quantity: requirement.PerRun)))
            .GroupBy(row => row.Id)
            .Select(rows => (rows.Key, names.GetValueOrDefault(rows.Key), rows.Sum(row => row.Quantity)));
    }
}

public enum CheaperOption { Neither, Buy, Make }

public record ComparisonPrice(long Copper, string Source, DateTimeOffset? ObservedAt, int? VendorBundle = null);

public record ReagentEstimate(int ItemId, string? Name, long Needed, long Held, ComparisonPrice? Price);

public record BuyOrMakeRow(int ItemId, string Name, long Quantity, ComparisonPrice? Ask, long? BuyCopper, long? MakeCopper,
    string Crafter, ReagentEstimate[] Reagents, CheaperOption Cheaper);

internal sealed record KnownCraft(CatalogRecipe Recipe, string Crafter);

internal sealed record ComparisonCandidate(int ItemId, string? Name, long Quantity, KnownCraft[] Recipes);
