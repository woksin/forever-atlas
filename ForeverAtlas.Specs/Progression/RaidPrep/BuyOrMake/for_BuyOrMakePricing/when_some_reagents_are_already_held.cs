using ForeverAtlas.Professions.Catalog;
using ForeverAtlas.Progression.RaidPrep.BuyOrMake;

namespace ForeverAtlas.Specs.Progression.RaidPrep.BuyOrMake.for_BuyOrMakePricing;

public class when_some_reagents_are_already_held : Specification
{
    BuyOrMakePricing _pricing = null!;
    ComparisonCandidate _candidate = null!;
    BuyOrMakeRow _result = null!;

    void Establish()
    {
        CatalogRecipe recipe = new(1, "Oil", "alchemy", 0, 0, 0, 0, [new(10, 2), new(20, 1)], new(30, 2));
        _candidate = new(30, "Oil", 3, [new(recipe, "Ash")]);
        _pricing = new(new Dictionary<int, ComparisonPrice> { [10] = new(40, "scan", null), [20] = new(10, "scan", null), [30] = new(20, "scan", null) },
            new Dictionary<int, long> { [10] = 3, [20] = 10 }, [], false);
    }

    void Because() => _result = _pricing.Compare(_candidate);

    [Fact] public void should_mark_making_cheaper() => _result.Cheaper.ShouldEqual(CheaperOption.Make);
    [Fact] public void should_price_only_unheld_reagents_for_two_whole_crafts() => _result.MakeCopper.ShouldEqual(40L);
    [Fact] public void should_not_use_more_stock_than_needed() => _result.Reagents.Select(reagent => reagent.Held).ShouldEqual(new long[] { 3, 2 });
    [Fact] public void should_name_the_crafter() => _result.Crafter.ShouldEqual("Ash");
}
