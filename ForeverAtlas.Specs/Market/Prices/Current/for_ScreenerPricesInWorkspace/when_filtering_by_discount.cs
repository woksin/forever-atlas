using Cratis.Arc.Queries;
using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Inventory.ItemCatalog;
using ForeverAtlas.Market.Prices.Current;

namespace ForeverAtlas.Specs.Market.Prices.Current.for_ScreenerPricesInWorkspace;

public class when_filtering_by_discount : Specification
{
    ScreenerPrice[] _results = [];

    void Because()
    {
        var page = new ScreenerPage(0, 10, new Sorting(nameof(ScreenerPrice.DiscountPercent), SortDirection.Descending), null, string.Empty,
            true, null, false, TimeProvider.System, 10);
        var prices = new[]
        {
            Price(1, 95, 100),
            Price(2, 70, 100),
            Price(3, 80, 100),
            Price(4, 50, null),
            Price(5, null, 100),
            Price(6, 100, 100)
        };

        _results = page.Read(prices, new HashSet<int>(), new Dictionary<int, ItemInfoObservation>()).ToArray();
    }

    [Fact] void should_exclude_rows_below_the_minimum_or_without_a_discount() => _results.Select(row => row.ItemId).ShouldEqual(new[] { 2, 3 });
    [Fact] void should_report_the_discount_as_a_percent_of_the_reference() => _results[0].DiscountPercent.ShouldEqual(30d);

    static ScreenerPrice Price(int id, long? ask, long? reference) => new(
        default!, id, $"Item {id}", string.Empty, ask, reference, null, null, null, null, null, null, string.Empty,
        DateTimeOffset.UnixEpoch, default!, string.Empty, false, PriceHistoryDepth.Empty, PriceHistoryDepth.Empty, null, null, null);
}
