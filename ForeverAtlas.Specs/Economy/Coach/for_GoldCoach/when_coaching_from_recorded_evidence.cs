using ForeverAtlas.Ledger;
using ForeverAtlas.Market.BestUse;
using ForeverAtlas.Market.Selling.PriceBands;
using ForeverAtlas.Today.ActivityYield;
using GoldCoachView = ForeverAtlas.Economy.Coach.GoldCoach;

namespace ForeverAtlas.Specs.Economy.Coach.for_GoldCoach;

public class when_coaching_from_recorded_evidence : Specification
{
    static readonly HashSet<int> _unprotected = [];
    static readonly Dictionary<int, PriceBandOutcomes[]> _noBands = [];

    [Fact]
    public void should_measure_category_shares_against_their_own_direction()
    {
        var mix = GoldCoachView.CategoryShares([
            new(LedgerCategory.AuctionSale, CashDirection.Income, 62_000, 3),
            new(LedgerCategory.RawGold, CashDirection.Income, 38_000, 2),
            new(LedgerCategory.Repairs, CashDirection.Expense, 25_000, 2),
        ]);
        var headline = GoldCoachView.HeadlineFor(mix)!;

        (headline.LowNetGold, headline.HighNetGold, headline.LargestIncome?.Category, headline.LargestIncome?.Share)
            .ShouldEqual((7m, 8m, (LedgerCategory?)LedgerCategory.AuctionSale, (decimal?)0.62m));
        mix.Single(row => row.Category == LedgerCategory.Repairs).Share.ShouldEqual(1m);
    }

    [Fact]
    public void should_rank_only_supported_activity_by_its_lower_bound()
    {
        var plays = GoldCoachView.Plays([
            new(YieldActivity.CooldownCrafts, 2, 2, 100m, 200m),
            new(YieldActivity.RaidCash, 4, 4, 4m, 500m),
            new(YieldActivity.Farming, 3, 3, 5m, 30m),
        ], [], _noBands, _unprotected);

        plays.Activity!.Activity.ShouldEqual(YieldActivity.Farming);
    }

    [Fact]
    public void should_flag_repeated_expiries_even_when_the_expiry_rate_is_unknown()
    {
        var leaks = GoldCoachView.Leaks([], [new("item:1", 1, null, 2, 6, 0, 8, 0.25m, null, true, false)], _unprotected);
        var expiry = leaks.Expiries.Single();

        (expiry.ItemId, expiry.Expired, expiry.Sold).ShouldEqual((1, 6, 2));
        Assert.Null(expiry.ExpiryEstimate);
    }

    [Fact]
    public void should_not_suggest_a_protected_item_even_if_its_value_beats_vendor()
    {
        static HeldItemUses Holding(int id) => new(id, 2, false, "market", [
            new(ItemUseKinds.Sell, 1000, 2000, "", null, false),
            new(ItemUseKinds.Vendor, 100, 200, "", null, false),
        ]);
        var protectedItem = 1;
        var plays = GoldCoachView.Plays([], [Holding(protectedItem), Holding(2)],
            new Dictionary<int, PriceBandOutcomes[]> { [protectedItem] = [new("above", 10, 0, 0, 10, 1m)] }, new HashSet<int> { protectedItem });

        plays.Held.Single().ItemId.ShouldEqual(2);
        Assert.Null(plays.HigherBand);
    }

    [Fact]
    public void should_leave_the_headline_unknown_without_ledger_evidence() =>
        Assert.Null(GoldCoachView.HeadlineFor(GoldCoachView.CategoryShares([])));
}
