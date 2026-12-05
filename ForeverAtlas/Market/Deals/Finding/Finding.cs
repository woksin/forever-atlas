using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Inventory.ItemCatalog.VendorFloor;
using ForeverAtlas.Market.Deals.Preferences;
using ForeverAtlas.Market.Prices.Current;
using ForeverAtlas.Market.Prices.SourceObservations;
using ForeverAtlas.Market.Selling.Preferences;
using ForeverAtlas.Market.Sources.Preferences;
using ForeverAtlas.Professions.Catalog;
using ForeverAtlas.Professions.Matrix;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Market.Deals.Finding;

/// <summary>
/// What a deal rests on. The sample count is the number of earlier priced scans, in the seven days before the scan
/// shown, that the typical price and the confidence were computed from.
/// </summary>
public record DealEvidence(
    string Source, string FactType, DateTimeOffset ObservedAt, bool IsStale, bool IsFixture, int SampleCount, string Confidence, long? UnitsListed);

/// <param name="ObservedAt">When the ask was observed. Null for a synthetic vendor price in a demo workspace.</param>
public record DealReagent(
    int ItemId, string ItemName, decimal Quantity, long UnitCopper, DateTimeOffset? ObservedAt, string Source, bool IsStale, bool IsFixture);

public record DealCraft(string RecipeName, string ProfessionKey, int OutputQuantity, string[] KnownBy, DealReagent[] Reagents, long TypicalUnitCopper);

/// <summary>
/// A price gap observed in the player's own scans. It is a candidate to check in game, never a promised return.
/// </summary>
/// <param name="AskCopper">The cheapest observed ask of the item per unit. Null for a craft spread, where the reagents carry the asks.</param>
/// <param name="CompareCopper">What the cost is compared with: the vendor price, the typical price, or the output's typical value after the cut.</param>
/// <param name="CostCopper">What is paid: the ask per unit, or the reagents of one craft.</param>
/// <param name="ProfitCopper">The gap per unit or per craft under the listed assumptions.</param>
/// <param name="PercentOfTypical">The ask as a share of the typical price, for a below-typical deal.</param>
/// <param name="VendorObservedAt">When the vendor price was observed, for a below-vendor deal.</param>
public record MarketDeal(
    string Kind, int ItemId, string ItemName, string Category, long? AskCopper, long CompareCopper, long CostCopper, long ProfitCopper,
    double? PercentOfTypical, DealEvidence Evidence, DateTimeOffset? VendorObservedAt, DealCraft? Craft, string[] Assumptions);

/// <param name="Note">Why the kind found nothing it could have, or why it is not computed.</param>
public record DealKindStatus(string Kind, bool Included, bool Computed, int Count, string? Note);

/// <summary>
/// The deals of one market for one workspace, computed on read from retained scan observations. Nothing is stored.
/// </summary>
/// <param name="ScannedItems">Items with a usable ask from one of the player's own scan sources.</param>
/// <param name="StaleItems">Of those, the items whose scan is older than the threshold or dated by inference.</param>
/// <param name="HiddenDeals">Deals beyond <see cref="MaximumDeals"/> that are not listed.</param>
[ReadModel]
public record MarketDeals(
    string MarketKey, DateTimeOffset ComputedAt, DealThresholds Thresholds, MarketDeal[] Deals, DealKindStatus[] Kinds,
    int ScannedItems, int StaleItems, int HiddenDeals, int? CutBasisPoints)
{
    internal const int MaximumDeals = 200;

    const string FlipBlocked = "Not computed. Your scan sources keep one price per item, so the gap to the next listing is unknown.";
    const string CutMissing = "Not computed. Record the auction-house cut for this market under Sell or keep first.";
    const string NoKnownRecipes = "No recipe with an observed output and reagents is recorded as known in this workspace.";

    public static Task<MarketDeals> DealsInMarket(WorkspaceId workspaceId, MarketKey marketKey, IReadModels models, TimeProvider clock) =>
        Find(workspaceId, marketKey, models, clock);

    internal static async Task<MarketDeals> Find(WorkspaceId workspaceId, MarketKey marketKey, IReadModels models, TimeProvider clock)
    {
        var now = clock.GetUtcNow();
        if (workspaceId is null || workspaceId == WorkspaceId.NotSet || marketKey is null || marketKey == MarketKey.NotSet ||
            await models.GetInstanceById<WorkspaceContents>(workspaceId.Value) is not { IsDeleted: false } workspace)
        {
            return new(marketKey?.Value ?? string.Empty, now, DealThresholds.Default, [], [], 0, 0, 0, null);
        }

        var preferences = await DealPreferences.Load(workspaceId, models);
        var thresholds = preferences.Thresholds;
        var order = (await models.GetInstanceById<PriceSourcePreference>(PriceSourcePreferenceId.For(workspaceId).Value))?.Sources;
        var maxAge = TimeSpan.FromHours(thresholds.MaxScanAgeHours);
        var all = (await models.Current<ItemSourceObservations>(row => row.MarketKey == marketKey))
            .Select(row => ScanQuote.From(row, order, workspace.IsDemo, now, maxAge)).OfType<ScanQuote>().ToArray();
        var quotes = all.Where(quote => thresholds.ShowStale || !quote.IsStale).ToDictionary(quote => quote.ItemId);

        var catalog = await models.Current<ItemInfo>(item => item.WorkspaceId == workspaceId);
        var floors = catalog.Select(ObservedVendorFloor.QuoteFor).OfType<VendorFloorQuote>().ToDictionary(quote => quote.ItemId);
        var fees = (await SellPreferences.Load(workspaceId, models)).Fees.FirstOrDefault(fee => fee.Market == marketKey.Value);
        var snapshot = await AccountSnapshot.Load(workspaceId, models, clock);
        var professions = await ProfessionState.Load(workspaceId, snapshot, models);
        var recipes = new KnownRecipes(professions.Catalog, professions.Professions, workspace.IsDemo);
        var prices = (await models.Current<ItemPrice>(price => price.MarketKey == marketKey)).ToDictionary(price => price.ItemId);
        var names = catalog.ToDictionary(item => item.Observation.ItemId, item => item.Observation.Name);
        var inputs = new DealInputs(quotes, floors, fees, recipes, itemId => Label(itemId, prices, names), workspace.IsDemo);

        var excluded = preferences.ExcludedItemIds.ToHashSet();
        var found = new Dictionary<string, MarketDeal[]>
        {
            [DealKinds.BelowVendor] = Accepted(DealRules.BelowVendor(inputs), DealKinds.BelowVendor, thresholds, excluded),
            [DealKinds.BelowTypical] = Accepted(DealRules.BelowTypical(inputs, thresholds), DealKinds.BelowTypical, thresholds, excluded),
            [DealKinds.CraftSpread] = Accepted(DealRules.CraftSpread(inputs, thresholds), DealKinds.CraftSpread, thresholds, excluded)
        };
        // Fresh evidence first, then the largest gap. The order is a sort, not a recommendation.
        var deals = found.Values.SelectMany(kind => kind)
            .OrderBy(deal => deal.Evidence.IsStale).ThenByDescending(deal => deal.ProfitCopper)
            .ThenBy(deal => deal.ItemId).ThenBy(deal => deal.Kind, StringComparer.Ordinal).ToArray();
        var craftNote = fees is null ? CutMissing : recipes.All.Any() ? null : NoKnownRecipes;
        DealKindStatus[] kinds =
        [
            .. DealKinds.Computed.Select(kind => new DealKindStatus(
                kind, thresholds.Kinds.Contains(kind), kind != DealKinds.CraftSpread || fees is not null, found[kind].Length,
                kind == DealKinds.CraftSpread ? craftNote : null)),
            new(DealKinds.FlipCandidate, false, false, 0, FlipBlocked)
        ];
        return new(
            marketKey.Value, now, thresholds, [.. deals.Take(MaximumDeals)], kinds, all.Length, all.Count(quote => quote.IsStale),
            Math.Max(0, deals.Length - MaximumDeals), fees?.CutBasisPoints);
    }

    static MarketDeal[] Accepted(IEnumerable<MarketDeal> deals, string kind, DealThresholds thresholds, HashSet<int> excluded) =>
        thresholds.Kinds.Contains(kind)
            ? [.. deals.Where(deal => !excluded.Contains(deal.ItemId) && deal.ProfitCopper > 0 && deal.ProfitCopper >= thresholds.MinimumProfitCopper)]
            : [];

    static (string Name, string Category) Label(int itemId, Dictionary<int, ItemPrice> prices, Dictionary<int, string> names)
    {
        prices.TryGetValue(itemId, out var price);
        var name = price?.ItemName is { } marketName && !string.IsNullOrWhiteSpace(marketName) ? marketName
            : names.TryGetValue(itemId, out var observed) && !string.IsNullOrWhiteSpace(observed) ? observed
            : price is { IsFixture: true } ? SyntheticCatalog.ItemLabel(itemId) : $"Item #{itemId}";
        return (name, price?.Category ?? ItemCategories.Other);
    }
}
