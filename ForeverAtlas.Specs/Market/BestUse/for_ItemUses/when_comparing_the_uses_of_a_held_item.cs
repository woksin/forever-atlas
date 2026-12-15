using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Market.BestUse;
using ForeverAtlas.Professions.Catalog;

namespace ForeverAtlas.Specs.Market.BestUse.for_ItemUses;

public class when_comparing_the_uses_of_a_held_item : Specification
{
    const int Held = 9001;
    const int Other = 9002;
    const int Made = 9003;
    static readonly DateTimeOffset _at = new(2031, 6, 1, 14, 2, 0, TimeSpan.Zero);

    ItemUse[] _ranked = null!;
    ItemUse _craftWithoutOtherCost = null!;
    ItemUse _sellWithOnlyAsk = null!;

    static ItemPriceQuote Quote(int id, long? ask, long? reference) =>
        new(id, ask, reference, null, _at, "scan", false) { ReferenceBasis = "median of 14 listings" };

    void Because()
    {
        var recipe = new CatalogRecipe(1, "Make it", "tailoring", 0, 0, 0, 0, [new(Held, 2), new(Other, 1)], new(Made, 1));
        var prices = new PriceBook(new Dictionary<int, ItemPriceQuote>
        {
            [Held] = Quote(Held, 350, 300), [Other] = Quote(Other, 100, 90), [Made] = Quote(Made, 1100, 1000)
        }, new Dictionary<int, long>());
        _ranked = ItemUses.Rank(
        [
            ItemUses.Vendor(new(Held, 50, _at, "vendor scan", false), 10),
            ItemUses.Sell(prices.Quote(Held), true, 10),
            ItemUses.Craft(Held, recipe, prices, 10),
            ItemUses.Goal(Held, [], 10)
        ]);
        _craftWithoutOtherCost = ItemUses.Craft(Held, recipe,
            new PriceBook(new Dictionary<int, ItemPriceQuote> { [Made] = Quote(Made, 1100, 1000) }, new Dictionary<int, long>()), 10);
        _sellWithOnlyAsk = ItemUses.Sell(Quote(Held, 350, null), true, 10);
    }

    [Fact] void should_rank_by_value_per_unit_with_the_craft_net_of_other_reagents_split_over_the_held_quantity_per_craft() =>
        _ranked.Take(3).Select(use => (use.Kind, use.UnitCopper, use.TotalCopper)).ShouldEqual(
            [(ItemUseKinds.Craft, (long?)450, (long?)4500), (ItemUseKinds.Sell, 300, 3000), (ItemUseKinds.Vendor, 50, 500)]);

    [Fact] void should_list_a_use_without_data_last_with_the_reason() =>
        (_ranked[^1].Kind, _ranked[^1].UnitCopper, _ranked[^1].Unavailable)
            .ShouldEqual((ItemUseKinds.Goal, (long?)null, (string?)"No open goal asks for this item."));

    [Fact] void should_not_invent_a_craft_value_when_another_reagent_has_no_known_cost() =>
        (_craftWithoutOtherCost.UnitCopper, _craftWithoutOtherCost.Unavailable)
            .ShouldEqual(((long?)null, (string?)$"No cost is known for the other reagent item #{Other}."));

    [Fact] void should_not_value_a_sale_from_an_ask_alone() => _sellWithOnlyAsk.UnitCopper.ShouldBeNull();
}
