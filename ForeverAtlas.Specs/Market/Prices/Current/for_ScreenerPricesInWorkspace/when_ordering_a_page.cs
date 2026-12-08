using Cratis.Arc.Queries;
using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Inventory.ItemCatalog;
using ForeverAtlas.Market.Prices.Current;

namespace ForeverAtlas.Specs.Market.Prices.Current.for_ScreenerPricesInWorkspace;

public class when_ordering_a_page : Specification
{
    [Theory]
    [InlineData(null, false, 2, 3)]
    [InlineData(nameof(ScreenerPrice.AskCopper), false, 1, 3)]
    [InlineData(nameof(ScreenerPrice.AskCopper), true, 3, 1)]
    public void should_order_before_taking_the_window_and_keep_missing_prices_last(string? field, bool descending, int first, int second)
    {
        var sorting = field is null ? Sorting.None : new Sorting(field, descending ? SortDirection.Descending : SortDirection.Ascending);
        var page = new ScreenerPage(0, 2, sorting, null, string.Empty, false, null, false, TimeProvider.System);
        var prices = new[] { Price(1, "Copper", 10), Price(2, "Amber", null), Price(3, "Beryl", 30) };

        var results = page.Read(prices, new HashSet<int>(), new Dictionary<int, ItemInfoObservation>()).ToArray();

        results.Select(row => row.ItemId).ShouldEqual(new[] { first, second });
        results[0].PageHasNext.ShouldBeTrue();
    }

    static ScreenerPrice Price(int id, string name, long? ask) => new(
        default!, id, name, string.Empty, ask, null, null, null, null, null, null, null, string.Empty,
        DateTimeOffset.UnixEpoch, default!, string.Empty, false, PriceHistoryDepth.Empty, PriceHistoryDepth.Empty, null, null, null);
}
