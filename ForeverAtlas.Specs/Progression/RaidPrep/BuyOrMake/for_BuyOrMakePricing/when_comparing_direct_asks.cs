using ForeverAtlas.Professions.Catalog;
using ForeverAtlas.Progression.RaidPrep.BuyOrMake;

namespace ForeverAtlas.Specs.Progression.RaidPrep.BuyOrMake.for_BuyOrMakePricing;

public class when_comparing_direct_asks : Specification
{
    [Theory]
    [InlineData(30, 40, 30, 40, CheaperOption.Buy)]
    [InlineData(null, 40, null, 40, CheaperOption.Neither)]
    [InlineData(30, null, 30, null, CheaperOption.Neither)]
    [InlineData(40, 40, 40, 40, CheaperOption.Neither)]
    public void should_compare_only_when_both_options_are_priced(int? itemAsk, int? reagentAsk,
        int? buyTotal, int? makeTotal, CheaperOption cheaper)
    {
        Dictionary<int, ComparisonPrice> asks = [];
        if (itemAsk is { } item) asks[30] = new(item, "scan", null);
        if (reagentAsk is { } reagent) asks[SyntheticCatalog.FineThread] = new(reagent, "scan", null);
        var pricing = new BuyOrMakePricing(asks, new Dictionary<int, long>(), [], false);
        CatalogRecipe recipe = new(1, "Oil", "alchemy", 0, 0, 0, 0, [new(SyntheticCatalog.FineThread, 1)], new(30, 1));

        var result = pricing.Compare(new(30, "Oil", 1, [new(recipe, "Ash")]));

        (result.BuyCopper, result.MakeCopper, result.Cheaper).ShouldEqual(((long?)buyTotal, (long?)makeTotal, cheaper));
    }
}
