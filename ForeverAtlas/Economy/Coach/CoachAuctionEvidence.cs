using System.Reactive.Linq;
using System.Reactive.Threading.Tasks;
using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Market.Analytics;
using ForeverAtlas.Market.BestUse;
using ForeverAtlas.Market.Selling.Advisor;
using ForeverAtlas.Market.Selling.Assumptions;
using ForeverAtlas.Market.Selling.Outcomes;
using ForeverAtlas.Market.Selling.Preferences;
using ForeverAtlas.Market.Selling.PriceBands;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Economy.Coach;

internal sealed record CoachMarketInputs(string Key, IEnumerable<IItemPriceLookup> Prices, IVendorPriceLookup VendorPrices, MarketAnalyticsStore Analytics);

internal sealed record CoachAuctionEvidence(ObservedItemOutcomes[] Outcomes, IReadOnlySet<int> Protected, HeldItemUses[] Held,
    IReadOnlyDictionary<int, PriceBandOutcomes[]> Bands)
{
    const int MaxBandLookups = 20;
    internal static readonly CoachAuctionEvidence Empty = new([], new HashSet<int>(), [], new Dictionary<int, PriceBandOutcomes[]>());

    internal static async Task<CoachAuctionEvidence> Read(WorkspaceContents workspace, IReadModels models, TimeProvider clock,
        DateTimeOffset now, CoachMarketInputs? market, CancellationToken token)
    {
        var id = workspace.Id;
        var evidence = await AuctionOutcomeHistory.Evidence(id, models).FirstAsync().ToTask(token);
        var outcomes = AuctionOutcomeHistory.Summarize(evidence, new(null, null), now.AddDays(-AuctionOutcomeHistory.Days), now).Rows;
        if (market is null && outcomes.Length == 0) return Empty;

        var snapshot = await SellStock.LoadSnapshot(id, false, models, clock).WaitAsync(token);
        var preferences = await SellPreferences.Load(id, models).WaitAsync(token);
        var (stacks, _, _) = await SellStock.LoadProtected(id, snapshot, preferences, models).WaitAsync(token);
        var protectedItems = stacks.Where(stack => stack.Protection.IsProtected).Select(stack => stack.ItemId).Concat(preferences.KeepItemIds).ToHashSet();
        // The UI's price book and band histories do not attest AI disclosure rights for all contributing market sources.
        if (market is null) return Empty with { Outcomes = outcomes, Protected = protectedItems };

        var holdings = await HeldUses(workspace, snapshot, stacks, protectedItems, market, models).WaitAsync(token);
        var candidates = outcomes.Where(row => row.ItemId is > 0 && !protectedItems.Contains(row.ItemId.Value) &&
                row.SampleSize >= AuctionOutcomeHistory.Minimum && row.Sold >= 6)
            .OrderByDescending(row => row.Sold).ThenBy(row => row.ItemId).Take(MaxBandLookups).Select(row => row.ItemId!.Value).ToHashSet();
        var selection = AuctionOutcomeHistory.Select(evidence, new(null, null), now);
        var bands = await ItemPriceBandHistory.ForItems(id, candidates, selection, models, market.Analytics).WaitAsync(token);
        return new(outcomes, protectedItems, holdings, bands);
    }

    static Task<HeldItemUses[]> HeldUses(WorkspaceContents workspace, AccountSnapshot snapshot, SellStack[] stacks, IReadOnlySet<int> protectedItems,
        CoachMarketInputs market, IReadModels models)
    {
        if (string.IsNullOrWhiteSpace(market.Key)) return Task.FromResult(Array.Empty<HeldItemUses>());
        var key = market.Key.Trim();
        var quantities = stacks.Where(stack => !protectedItems.Contains(stack.ItemId) && stack.IsCurrent(snapshot.Now) &&
                stack.Holding.IsTransferable && stack.Bound != true && AuctionFeeEstimates.MarketOf(stack.Character) == key)
            .GroupBy(stack => stack.ItemId).ToDictionary(group => group.Key, group => group.Sum(stack => (long)stack.Quantity));
        return HeldUsesEvidence.Read(workspace, snapshot, key, quantities, models, market.Prices, market.VendorPrices);
    }
}
