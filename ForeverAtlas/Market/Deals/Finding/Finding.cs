using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Inventory.ItemCatalog.VendorFloor;
using ForeverAtlas.Inventory.Stock.Claims;
using ForeverAtlas.Market.Deals.Preferences;
using ForeverAtlas.Market.Prices.Current;
using ForeverAtlas.Market.Prices.SourceObservations;
using ForeverAtlas.Market.Selling.Preferences;
using ForeverAtlas.Market.Sources.Preferences;
using ForeverAtlas.Market.Sources.WorkspaceScans;
using ForeverAtlas.Professions.Matrix;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Market.Deals.Finding;

/// <summary>
/// Quote evidence for the item (the output for a craft). The sample count covers earlier priced scans in the
/// preceding seven days. For a craft, stale and fixture flags also cover the recipe and its reagents where applicable.
/// </summary>
public record DealEvidence(
    string Source, string FactType, DateTimeOffset ObservedAt, bool IsStale, bool IsFixture, int SampleCount, string Confidence, long? UnitsListed)
{
    public PriceHistoryDepth? HistoryDepth { get; init; }
}

/// <param name="ObservedAt">When the ask was observed, or the file time when the date was inferred.</param>
public record DealReagent(
    int ItemId, string ItemName, int Quantity, long UnitCopper, DateTimeOffset ObservedAt, string Source, string FactType, bool IsStale, bool IsFixture);

public record DealCraft(
    int RecipeId, string RecipeName, string ProfessionKey, int OutputQuantity, string[] KnownBy, DealReagent[] Reagents, long TypicalUnitCopper);

/// <summary>An assumption with a code for display localization and text for consumers such as the Today advisor.</summary>
public record DealAssumption(string Code, string Text, decimal? Amount = null, string? Source = null);

/// <summary>
/// A price gap observed in the player's own scans. It is a candidate to check in game, never a promised return.
/// </summary>
/// <param name="AskCopper">The cheapest observed ask of the item per unit. Null for a craft spread, where the reagents carry the asks.</param>
/// <param name="CompareCopper">What the cost is compared with: the vendor price, the typical price, or the output's typical value after the cut.</param>
/// <param name="CostCopper">What is paid: the ask per unit, or the reagents of one craft.</param>
/// <param name="ProfitCopper">The comparison gap per unit or per craft, not a realized or forecast profit.</param>
/// <param name="PercentOfTypical">The ask as a share of the typical price, for a below-typical deal.</param>
/// <param name="VendorObservedAt">When the vendor price was observed, for a below-vendor deal.</param>
public record MarketDeal(
    string Kind, int ItemId, string ItemName, string Category, long? AskCopper, long CompareCopper, long CostCopper, long ProfitCopper,
    double? PercentOfTypical, DealEvidence Evidence, DateTimeOffset? VendorObservedAt, DealCraft? Craft, DealAssumption[] Assumptions)
{
    public StockPosition? Stock { get; init; }
}

/// <param name="Note">A display code for why the kind found nothing it could have, or why it is not computed.</param>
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
    public int WarmingUpItems { get; init; }

    internal const int MaximumDeals = 200;

    static readonly DealKindStatus _flipBlocked = new(DealKinds.FlipCandidate, false, false, 0, "flip-blocked");

    const string CutMissing = "cut-missing";
    const string NoKnownRecipes = "no-known-recipes";

    /// <summary>Compatibility query for the Market UI: market-wide scans, including legacy scans without ownership.</summary>
    public static Task<MarketDeals> DealsInMarket(WorkspaceId workspaceId, MarketKey marketKey, IReadModels models, TimeProvider clock) =>
        Find(new(workspaceId, marketKey, WorkspaceOnly: false), models, clock);

    /// <summary>Only scans the workspace imported. A caller at a trust boundary must supply its authorized workspace.</summary>
    internal static Task<MarketDeals> DealsForWorkspace(WorkspaceId workspaceId, MarketKey marketKey, IReadModels models, TimeProvider clock) =>
        Find(new(workspaceId, marketKey, WorkspaceOnly: true), models, clock);

    static async Task<MarketDeals> Find(DealScope scope, IReadModels models, TimeProvider clock)
    {
        var (workspaceId, marketKey, workspaceOnly) = scope;
        var now = clock.GetUtcNow();
        if (workspaceId is null || workspaceId == WorkspaceId.NotSet || marketKey is null || string.IsNullOrWhiteSpace(marketKey.Value) ||
            await models.GetInstanceById<WorkspaceContents>(workspaceId.Value) is not { IsDeleted: false } workspace)
        {
            return new(marketKey?.Value ?? string.Empty, now, DealThresholds.Default, [], [_flipBlocked], 0, 0, 0, null);
        }

        var preferences = await DealPreferences.Load(workspaceId, models);
        var thresholds = preferences.Thresholds;
        var order = (await models.GetInstanceById<PriceSourcePreference>(PriceSourcePreferenceId.For(workspaceId).Value))?.Sources;
        var maxAge = TimeSpan.FromHours(thresholds.MaxScanAgeHours);
        var allowFixtures = !workspaceOnly && workspace.IsDemo;
        var scans = await scope.ReadScans(models);
        var all = scans.Select(row => ScanQuote.From(row.ItemId, row.Sources, order, allowFixtures, now, maxAge))
            .OfType<ScanQuote>().ToArray();
        var quotes = all.Where(quote => thresholds.ShowStale || !quote.IsStale).ToDictionary(quote => quote.ItemId);

        var catalog = await models.Current<ItemInfo>(item => item.WorkspaceId == workspaceId);
        var floors = catalog.Select(ObservedVendorFloor.QuoteFor).OfType<VendorFloorQuote>().ToDictionary(quote => quote.ItemId);
        var fees = await RecordedFees(workspaceId, marketKey, models);
        var snapshot = await AccountSnapshot.Load(workspaceId, models, clock);
        var professions = await ProfessionState.Load(workspaceId, snapshot, models);
        var recipes = new KnownRecipes(professions.Catalog, professions.Professions, allowFixtures);
        var prices = await scope.ReadMarketLabels(models);
        var names = catalog.ToDictionary(item => item.Observation.ItemId, item => item.Observation.Name);
        var inputs = new DealInputs(quotes, floors, fees, recipes, itemId => Label(itemId, prices, names, workspace.IsDemo));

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
            _flipBlocked
        ];
        var visible = deals.Take(MaximumDeals).ToArray();
        if (!workspaceOnly) visible = await IncludeStock(visible, workspace, snapshot, models);
        return new(
            marketKey.Value, now, thresholds, visible, kinds, all.Length, all.Count(quote => quote.IsStale),
            Math.Max(0, deals.Length - MaximumDeals), fees?.CutBasisPoints)
        {
            WarmingUpItems = quotes.Values.Count(quote => quote.HistoryDepth?.IsWarmingUp == true)
        };
    }

    static async Task<MarketDeal[]> IncludeStock(MarketDeal[] deals, WorkspaceContents workspace, AccountSnapshot snapshot, IReadModels models)
    {
        if (deals.Length == 0) return deals;
        var positions = (await StockBalances.Load(workspace, snapshot, models)).PositionsFor(deals.Select(deal => deal.ItemId));
        return [.. deals.Select(deal => deal with { Stock = positions[deal.ItemId] })];
    }

    readonly record struct DealScope(WorkspaceId WorkspaceId, MarketKey MarketKey, bool WorkspaceOnly)
    {
        internal async Task<IEnumerable<(int ItemId, AuctionSourceObservation[] Sources)>> ReadScans(IReadModels models)
        {
            var (workspaceId, marketKey, workspaceOnly) = this;
            return workspaceOnly
                ? (await models.Current<WorkspaceItemScan>(row => row.WorkspaceId == workspaceId && row.MarketKey == marketKey))
                    .Select(row => (row.ItemId, row.Sources))
                : (await models.Current<ItemSourceObservations>(row => row.MarketKey == marketKey)).Select(row => (row.ItemId, row.Sources));
        }

        internal async Task<Dictionary<int, ItemPrice>> ReadMarketLabels(IReadModels models)
        {
            var marketKey = MarketKey;
            return WorkspaceOnly ? []
                : (await models.Current<ItemPrice>(price => price.MarketKey == marketKey)).ToDictionary(price => price.ItemId);
        }
    }

    static async Task<SellFeeEvidence?> RecordedFees(WorkspaceId workspaceId, MarketKey marketKey, IReadModels models) =>
        (await SellPreferences.Load(workspaceId, models)).Fees.FirstOrDefault(fee =>
            fee.Market == marketKey.Value && fee.CutBasisPoints is >= 0 and <= 10_000);

    static MarketDeal[] Accepted(IEnumerable<MarketDeal> deals, string kind, DealThresholds thresholds, HashSet<int> excluded) =>
        thresholds.Kinds.Contains(kind)
            ? [.. deals.Where(deal => !excluded.Contains(deal.ItemId) && deal.ProfitCopper > 0 && deal.ProfitCopper >= thresholds.MinimumProfitCopper)]
            : [];

    static (string Name, string Category) Label(int itemId, Dictionary<int, ItemPrice> prices, Dictionary<int, string> names, bool demoWorkspace)
    {
        prices.TryGetValue(itemId, out var price);
        // Display metadata may come from the market's item view, but no price from that view is used.
        if (!demoWorkspace && price is { IsFixture: true })
        {
            price = null;
        }

        var name = price?.ItemName is { } marketName && !string.IsNullOrWhiteSpace(marketName) ? marketName
            : names.TryGetValue(itemId, out var observed) && !string.IsNullOrWhiteSpace(observed) ? observed
            : $"Item #{itemId}";
        return (name, price?.Category ?? ItemCategories.Other);
    }
}
