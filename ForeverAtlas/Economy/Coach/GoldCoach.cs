using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Exporting;
using ForeverAtlas.Ledger;
using ForeverAtlas.Ledger.Statement;
using ForeverAtlas.Market.Analytics;
using ForeverAtlas.Market.BestUse;
using ForeverAtlas.Market.Selling.Outcomes;
using ForeverAtlas.Market.Selling.PriceBands;
using ForeverAtlas.Today.ActivityYield;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Economy.Coach;

public record CoachCategoryShare(LedgerCategory Category, CashDirection Direction, long Copper, decimal Share);

public record CoachHeadline(decimal LowNetGold, decimal HighNetGold, CoachCategoryShare? LargestIncome);

public record CoachExpiryLeak(int ItemId, int Sold, int Expired, int SampleSize, decimal? ExpiryEstimate);

public record CoachLeaks(decimal? FeesAndDepositsCopper, decimal? RepairsCopper, CoachExpiryLeak[] Expiries);

public record CoachHeldItem(int ItemId, long Quantity, string Use, long BestUnitCopper, long VendorUnitCopper, string MarketKey);

public record CoachPriceBand(int ItemId, int Sold, int SampleSize, decimal SellThrough);

public record CoachPlays(ActivityYieldRow? Activity, CoachHeldItem[] Held, CoachPriceBand? HigherBand);

/// <summary>A rolling view of recorded ledger cash and manual decisions, not a valuation of the account.</summary>
[ReadModel]
public record GoldCoach(DateTimeOffset AsOf, int WindowDays, bool IsDemo, CoachHeadline? Headline, CoachCategoryShare[] Mix,
    ActivityYieldRow[] Activities, CoachLeaks LeakSummary, CoachPlays WeeklyPlays)
{
    const int MinimumRatedSessions = 3;
    const int MaxExpiryRows = 5;
    const decimal GoodSellThrough = 0.60m;
    const decimal CopperPerGold = 10_000m;

    [NotAnExport("Composes the selected workspace's in-app coaching view; the direct-loopback MCP projection is separately private.")]
    public static Task<GoldCoach> GoldCoachForWorkspace(WorkspaceId workspaceId, string marketKey, IReadModels models, TimeProvider clock,
        IEnumerable<IItemPriceLookup> prices, IVendorPriceLookup vendorPrices, MarketAnalyticsStore analytics) =>
        GoldCoachQuery.Read(workspaceId, models, clock, new(marketKey, prices, vendorPrices, analytics), CancellationToken.None);

    internal static CoachCategoryShare[] CategoryShares(IEnumerable<LedgerCategoryTotal> totals) => [.. totals
        .GroupBy(total => total.Direction).OrderBy(group => group.Key)
        .SelectMany(group =>
        {
            var denominator = group.Sum(total => (decimal)total.Copper);
            return group.Where(total => total.Copper > 0 && denominator > 0)
                .OrderByDescending(total => total.Copper).ThenBy(total => total.Category)
                .Select(total => new CoachCategoryShare(total.Category, total.Direction, total.Copper, total.Copper / denominator));
        })];

    internal static CoachHeadline? HeadlineFor(CoachCategoryShare[] mix)
    {
        if (mix.Length == 0) return null;
        var netGold = mix.Sum(row => row.Direction == CashDirection.Income ? (decimal)row.Copper : -(decimal)row.Copper) / CopperPerGold;
        // Round the recorded net outward to whole gold, not a confidence interval or an estimate of missing transactions.
        return new(decimal.Floor(netGold), decimal.Ceiling(netGold), mix.Where(row => row.Direction == CashDirection.Income)
            .OrderByDescending(row => row.Copper).ThenBy(row => row.Category).FirstOrDefault());
    }

    internal static CoachLeaks Leaks(CoachCategoryShare[] mix, IEnumerable<ObservedItemOutcomes> outcomes, IReadOnlySet<int> protectedItems)
    {
        decimal? Spend(params LedgerCategory[] categories) => mix.Where(row => row.Direction == CashDirection.Expense && categories.Contains(row.Category))
            .Select(row => (decimal?)row.Copper).Aggregate((decimal?)null, (total, value) => (total ?? 0) + value);
        // A count-based warning can precede the source's minimum sample for publishing an expiry rate.
        var expiries = outcomes.Where(row => row.ItemId is > 0 && !protectedItems.Contains(row.ItemId.Value) &&
                row.Expired >= 6 && row.Expired >= 2L * row.Sold && row.Expired > row.SampleSize / 2)
            .OrderByDescending(row => row.Expired).ThenBy(row => row.ItemId).Take(MaxExpiryRows)
            .Select(row => new CoachExpiryLeak(row.ItemId!.Value, row.Sold, row.Expired, row.SampleSize, row.ExpiryEstimate));
        return new(Spend(LedgerCategory.AuctionFees, LedgerCategory.Deposits), Spend(LedgerCategory.Repairs), [.. expiries]);
    }

    internal static CoachPlays Plays(IEnumerable<ActivityYieldRow> activities, IEnumerable<HeldItemUses> held,
        IReadOnlyDictionary<int, PriceBandOutcomes[]> bands, IReadOnlySet<int> protectedItems)
    {
        var activity = activities.Where(row => row.RatedSessions >= MinimumRatedSessions && row.LowCopperPerHour is > 0 && row.HighCopperPerHour is not null)
            .OrderByDescending(row => row.LowCopperPerHour).ThenBy(row => row.Activity).FirstOrDefault();
        var items = held.Where(item => !protectedItems.Contains(item.ItemId) && item.HeldQuantity > 0)
            .Select(BetterThanVendor).OfType<CoachHeldItem>()
            .OrderByDescending(item => (item.BestUnitCopper - item.VendorUnitCopper) * (decimal)item.Quantity).ThenBy(item => item.ItemId).Take(5);
        var higher = bands.Where(pair => !protectedItems.Contains(pair.Key)).SelectMany(pair => pair.Value
                .Where(band => band.Band == ItemPriceBandHistory.Above && band.SellThrough >= GoodSellThrough)
                .Select(band => new CoachPriceBand(pair.Key, band.Sold, band.SampleSize, band.SellThrough!.Value)))
            .OrderByDescending(band => band.SellThrough).ThenByDescending(band => band.SampleSize).ThenBy(band => band.ItemId).FirstOrDefault();
        return new(activity, [.. items], higher);
    }

    static CoachHeldItem? BetterThanVendor(HeldItemUses item)
    {
        var vendor = item.Uses.FirstOrDefault(use => use.Kind == ItemUseKinds.Vendor && !use.IsFixture)?.UnitCopper;
        var best = item.Uses.FirstOrDefault(use => !use.IsFixture && (use.Kind is ItemUseKinds.Sell or ItemUseKinds.Craft) && use.UnitCopper > vendor);
        return best?.UnitCopper is { } copper && vendor is { } floor
            ? new(item.ItemId, item.HeldQuantity, best.Kind, copper, floor, item.MarketKey) : null;
    }
}
