using ForeverAtlas.Market.Prices.Current;
using ForeverAtlas.Specs.Market.Prices.Current.for_ScreenerPricesInWorkspace.given;

namespace ForeverAtlas.Specs.Market.Prices.Current.for_ScreenerPricesInWorkspace;

public class when_filtering_at_sixty_percent_sell_through : own_auction_outcomes
{
    IReadOnlySet<int> _results = null!;

    void Because() => _results = new ScreenerSellingFilter(60, false).MatchingItems(_evidence, [], _now);

    [Fact] void should_keep_only_the_item_with_enough_recent_own_outcomes_and_sales() => _results.ShouldEqual(new[] { 1 });
}
