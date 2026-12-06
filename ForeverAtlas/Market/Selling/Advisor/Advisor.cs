using ForeverAtlas.Market.Analytics;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.Restock;
using ForeverAtlas.Inventory.Restock.Listing;
using ForeverAtlas.Inventory.Restock.Templates;
using ForeverAtlas.Inventory.Restock.Templates.Listing;
using ForeverAtlas.Inventory.Stock.Claims;
using ForeverAtlas.Market.Prices.Current;
using ForeverAtlas.Market.Selling.ListingValues;
using ForeverAtlas.Market.Selling.Preferences;
using ForeverAtlas.Market.Selling.Assumptions;
using ForeverAtlas.Market.Selling.PostingRules;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Progression.Gear.GearSets;
using ForeverAtlas.Progression.RaidPrep;
using ForeverAtlas.Workshop.Production.Listing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Market.Selling.Advisor;

public record SellQuote(long? AskCopper, long? ReferenceCopper, string ReferenceMethod, string Provider, string FactType,
    string Confidence, DateTimeOffset ObservedAt, bool IsFixture, int? Listings, long? AvailableQuantity)
{
    public PriceHistoryDepth? HistoryDepth { get; init; }
}

[ReadModel]
public record SellAdvice(
    CharacterId CharacterId, string CharacterName, int ItemId, string ItemName, int StackNumber, int Quantity, string Location,
    DateTimeOffset? StockObservedAt, string StockKnowledge, string? StockSource, string? Market, SellDecision Decision, string[] Reasons,
    SellQuote? Auction, SellFeeEvidence? Fees, SellVendorEvidence? Vendor, long? AuctionUnitCopper,
    long? AfterCutCopper, long? ProceedsCopper, DateTimeOffset? EvidenceExpiresAt)
{
    public ListingValue? SellThroughValue { get; init; }
    public StockPosition? Stock { get; init; }
    public PostingSuggestion? Posting { get; init; }

    internal SellProtection Protection { get; init; }
    internal bool IsBound { get; init; }
    internal string? CacheReasonCode { get; init; }

    public static async Task<IEnumerable<SellAdvice>> SellOrKeep(
        WorkspaceId workspaceId, CharacterId? characterId, IReadModels models, TimeProvider clock, MarketAnalyticsStore analytics)
    {
        var rows = (await Calculate(new(workspaceId, characterId, AllowFixture: true, IncludeStock: true, IncludePosting: true), models, clock)).ToArray();
        var quotes = rows.Select(ListingQuoteFor).ToArray();
        var estimates = await ListingValueCalculator.ForQuotes(workspaceId, quotes, models, clock.GetUtcNow(), analytics);
        return rows.Select((row, index) => row with { SellThroughValue = estimates[index] }).ToArray();
    }

    internal static ListingQuote? ListingQuoteFor(SellAdvice row) => row is
        { Decision: SellDecision.Post, Auction: { IsFixture: false } auction, AuctionUnitCopper: { } target, AfterCutCopper: { } afterCut }
            ? new(row.ItemId, target, auction.AskCopper, afterCut, row.Fees?.DepositCopper) { HistoryDepth = auction.HistoryDepth }
            : null;

    internal static Task<IEnumerable<SellAdvice>> Calculate(
        WorkspaceId workspaceId, CharacterId? characterId, IReadModels models, TimeProvider clock, bool allowFixture) =>
        Calculate(new(workspaceId, characterId, allowFixture, IncludeStock: false), models, clock);

    internal static Task<IEnumerable<SellAdvice>> ForSellExport(WorkspaceId workspaceId, CharacterId characterId, IReadModels models, TimeProvider clock) =>
        Calculate(new(workspaceId, characterId, AllowFixture: false, IncludeStock: false, IncludePosting: true), models, clock);

    internal static Task<IEnumerable<SellAdvice>> ForVendorCaptures(WorkspaceId workspaceId, VendorCaptureScope scope, IReadModels models, TimeProvider clock) =>
        Calculate(new(workspaceId, null, AllowFixture: false, IncludeStock: true, Captures: scope), models, clock);

    internal readonly record struct VendorCaptureScope(string? Market, int? ItemId)
    {
        internal bool Includes(SellStack stack) => stack.Holding.IsTransferable &&
            (Market is null || AuctionFeeEstimates.MarketOf(stack.Character) == Market) && (ItemId is null || stack.ItemId == ItemId);
    }

    readonly record struct SellScope(WorkspaceId WorkspaceId, CharacterId? CharacterId, bool AllowFixture, bool IncludeStock, VendorCaptureScope? Captures = null, bool IncludePosting = false)
    {
        internal bool Includes(SellStack stack) => (CharacterId is null || stack.Character.Id == CharacterId) &&
            (Captures?.Includes(stack) ?? stack.Bound != true);
    }

    static async Task<IEnumerable<SellAdvice>> Calculate(SellScope scope, IReadModels models, TimeProvider clock)
    {
        var (workspaceId, characterId, allowFixture, includeStock, captures, includePosting) = scope;
        if (workspaceId is null || workspaceId == WorkspaceId.NotSet ||
            await models.GetInstanceById<WorkspaceContents>(workspaceId.Value) is not { IsDeleted: false } workspace) return [];

        var snapshot = await AccountSnapshot.Load(workspaceId, models, clock);
        // A real import into a demo workspace (or vice versa) is not stock for advice in the opposite mode.
        var characters = snapshot.Characters.Where(character => character.IsDemo == workspace.IsDemo).ToArray();
        var characterIds = characters.Select(character => character.Id).ToHashSet();
        snapshot = snapshot with
        {
            Characters = characters,
            Holdings = [.. snapshot.Holdings.Where(holding => characterIds.Contains(holding.CharacterId))]
        };
        if (characterId is not null && !snapshot.Characters.Any(character => character.Id == characterId)) return [];
        var preferences = await SellPreferences.Load(workspaceId, models);
        var plans = await models.Current<SavedPlan>(plan => plan.WorkspaceId == workspaceId && !plan.IsArchived);
        var raidPrep = await models.GetInstanceById<RaidPrepBook>(workspaceId.Value);
        // Compute protections over the entire workspace before applying a character filter.
        var gearSets = await models.Current<CharacterGearSets>(sets => sets.WorkspaceId == workspaceId);
        var profiles = await models.Current<RestockProfile>(profile => profile.WorkspaceId == workspaceId);
        var restock = EffectiveRestock.Apply(await RestockTemplateBook.Load(workspaceId, models), characters, profiles);
        var stacks = SellStock.Protect(snapshot, plans, raidPrep, preferences.KeepItemIds, gearSets)
            .KeepRestockTargets(restock, snapshot.Now)
            .KeepQuestNeeds(snapshot)
            .Where(scope.Includes).ToArray();
        var positions = includeStock && stacks.Length > 0
            ? (await StockBalances.Load(workspaceId, snapshot, new(preferences.KeepItemIds, restock, plans), models)).PositionsFor(stacks.Select(stack => stack.ItemId))
            : null;
        var applyRules = includePosting && preferences.PostingRules is { Length: > 0 } && stacks.Length > 0;
        var catalog = applyRules ? await models.Current<ItemInfo>(item => item.WorkspaceId == workspaceId) : null;
        var quotes = await LoadPrices(stacks, models);
        var fees = await AuctionFeeEstimates.Load(workspaceId, preferences, models, snapshot.Now, catalog);
        var prices = new PriceBook(quotes, fees,
            preferences.VendorPrices.ToDictionary(price => (price.Market, price.ItemId)));
        var threshold = preferences.Threshold with { IncludeFixture = allowFixture && preferences.Threshold.IncludeFixture };

        var rows = stacks.Select(stack =>
        {
            // Compare prices for protected stock too, but keep the original protection for the capture view.
            var priced = captures is not null ? stack with { Protection = default } : stack;
            return SellValuation.Evaluate(priced, prices.For(stack, captures is not null), threshold, snapshot.Now) with
            {
                Stock = positions?.GetValueOrDefault(stack.ItemId),
                Protection = stack.Protection,
                IsBound = stack.Bound == true
            };
        }).ToArray();
        if (applyRules)
        {
            var evidence = await PostingEvidence.Load(preferences, workspaceId, snapshot,
                quotes.Keys.Select(key => (key.Item1, key.Item2)), models, catalog);
            HeldPosting.Apply(rows, stacks, evidence, fees, threshold, snapshot.Now);
        }
        return rows;
    }

    readonly record struct PriceBook(Dictionary<(string, int), ItemPrice> Quotes, AuctionFeeEstimates Fees,
        Dictionary<(string, int), SellVendorEvidence> Vendors)
    {
        internal SellPriceEvidence For(SellStack stack, bool capturedVendor)
        {
            var market = AuctionFeeEstimates.MarketOf(stack.Character);
            var quote = market is null ? null : Quotes.GetValueOrDefault((market, stack.ItemId));
            var vendor = capturedVendor ? CapturedVendor(stack, market) : market is null ? null : Vendors.GetValueOrDefault((market, stack.ItemId));
            var fee = market is null ? null : Fees.For(market, stack.ItemId, stack.Quantity,
                stack.VendorSellCopper, quote?.IsFixture == true || quote?.FactType == FactTypes.Fixture);
            return new(market, quote, fee, vendor);
        }

        static SellVendorEvidence? CapturedVendor(SellStack stack, string? market) =>
            stack is { VendorSellCopper: { } copper, Holding.ObservedAt: { } at }
                ? new(market ?? string.Empty, stack.ItemId, copper, "client-bag-bank", at)
                : null;
    }

    static async Task<Dictionary<(string, int), ItemPrice>> LoadPrices(SellStack[] stacks, IReadModels models)
    {
        var result = new Dictionary<(string, int), ItemPrice>();
        foreach (var market in stacks.GroupBy(stack => AuctionFeeEstimates.MarketOf(stack.Character)).Where(group => group.Key is not null))
        {
            var key = new MarketKey(market.Key!);
            var ids = market.Select(stack => stack.ItemId).ToHashSet();
            foreach (var price in (await models.Current<ItemPrice>(price => price.MarketKey == key)).Where(price => ids.Contains(price.ItemId)))
                result[(key.Value, price.ItemId)] = price;
        }
        return result;
    }
}
