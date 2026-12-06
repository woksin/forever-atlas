using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.ItemCatalog;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Market.Prices.Current;
using ForeverAtlas.Market.Selling.Advisor;
using ForeverAtlas.Market.Selling.Preferences;
using ForeverAtlas.Professions.Catalog;
using ForeverAtlas.Professions.Matrix;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Market.Selling.PostingRules;

internal sealed class PostingEvidence(
    Dictionary<PostingRuleScope, PostingRule> rules, Dictionary<int, ItemInfoObservation> catalog,
    Dictionary<(string, int), PostingEvidence.Cost> costs)
{
    internal readonly record struct Cost(decimal UnitCopper, DateTimeOffset? ExpiresAt);
    internal PostingRule? RuleFor(int item) => PostingRule.For(rules, item, Item(item));
    internal ItemInfoObservation? Item(int item) => catalog.GetValueOrDefault(item);
    internal int StackFor(PostingRule rule, int item) => Math.Min(rule.StackSize, Item(item)?.StackSize ?? rule.StackSize);

    internal Cost? FloorFor(PostingRule rule, string? market, int item, long? vendor) => rule.FloorSource switch
    {
        "fixed" when rule.FixedFloorCopper is { } fixedFloor => new(fixedFloor, null),
        "vendor" when (vendor ?? Item(item)?.VendorSellCopper) is { } sell => new(sell, null),
        "craft" when market is not null && costs.TryGetValue((market, item), out var craft) => craft,
        _ => null
    };

    internal static async Task<PostingEvidence> Load(SellPreferences preferences, WorkspaceId workspace, AccountSnapshot snapshot,
        IEnumerable<(string Market, int Item)> targets, IReadModels models, IEnumerable<ItemInfo>? items = null)
    {
        var rules = (preferences.PostingRules ?? []).ToDictionary(rule => rule.Scope);
        var catalog = (items ?? await models.Current<ItemInfo>(item => item.WorkspaceId == workspace))
            .Select(item => item.Observation).Where(item => item.ObservedAt <= snapshot.Now).ToDictionary(item => item.ItemId);
        var craft = targets.Distinct().Where(target => PostingRule.For(rules, target.Item, catalog.GetValueOrDefault(target.Item))?.FloorSource == "craft").ToArray();
        return new(rules, catalog, craft.Length == 0 ? [] : await LoadCosts(workspace, snapshot, preferences.Threshold, craft, models));
    }

    static async Task<Dictionary<(string, int), Cost>> LoadCosts(WorkspaceId workspace, AccountSnapshot snapshot, SellThreshold threshold,
        (string Market, int Item)[] targets, IReadModels models)
    {
        var state = await ProfessionState.Load(workspace, snapshot with { Characters = [.. snapshot.Characters.Where(character => !character.IsDemo)] }, models);
        var result = new Dictionary<(string, int), Cost>();
        var age = TimeSpan.FromHours(threshold.MaxAgeHours);
        foreach (var market in targets.ToLookup(target => target.Market, target => target.Item))
        {
            var key = new MarketKey(market.Key);
            var asks = (await models.Current<ItemPrice>(price => price.MarketKey == key))
                .Where(price => IsReagentAsk(price, snapshot.Now, age, threshold.MinimumConfidence)).ToDictionary(price => price.ItemId);
            foreach (var item in market)
            {
                var cost = CheapestObservedCost(state.Catalog.Producing(item), asks, age);
                if (cost is { } known) result[(market.Key, item)] = known;
            }
        }
        return result;
    }

    static bool IsReagentAsk(ItemPrice price, DateTimeOffset now, TimeSpan age, string minimumConfidence) =>
        price is { IsFixture: false, AskCopper: > 0, Listings: not 0, AvailableQuantity: not 0 } &&
        price.FactType is FactTypes.Observed or FactTypes.Official or FactTypes.Community &&
        price.ObservedAt <= now && now - price.ObservedAt < age && SellValuation.Rank(price.Confidence) >= SellValuation.Rank(minimumConfidence);

    static Cost? CheapestObservedCost(IEnumerable<CatalogRecipe> recipes, Dictionary<int, ItemPrice> asks, TimeSpan age)
    {
        Cost? best = null;
        foreach (var recipe in recipes.Where(recipe => recipe.IsObserved && recipe.HasKnownReagents && recipe.Reagents.Count > 0))
        {
            var cost = DirectCost(recipe, asks, age);
            if (cost is { } known && (best is null || known.UnitCopper < best.Value.UnitCopper)) best = known;
        }
        return best;
    }

    static Cost? DirectCost(CatalogRecipe recipe, Dictionary<int, ItemPrice> asks, TimeSpan age)
    {
        var total = 0m;
        var expiresAt = DateTimeOffset.MaxValue;
        foreach (var reagent in recipe.Reagents)
        {
            if (!asks.TryGetValue(reagent.ItemId, out var price) || price.AvailableQuantity is { } quantity && quantity < reagent.Quantity) return null;
            var expiry = price.ObservedAt + age;
            if (expiresAt > expiry) expiresAt = expiry;
            total += (decimal)price.AskCopper!.Value * reagent.Quantity;
        }
        return new(total / recipe.Output.Quantity, expiresAt);
    }
}
