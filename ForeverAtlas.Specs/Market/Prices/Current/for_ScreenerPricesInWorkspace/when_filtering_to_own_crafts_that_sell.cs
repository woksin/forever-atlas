using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Market.Prices.Current;
using ForeverAtlas.Professions.Recipes.Observing;
using ForeverAtlas.Specs.Market.Prices.Current.for_ScreenerPricesInWorkspace.given;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Market.Prices.Current.for_ScreenerPricesInWorkspace;

public class when_filtering_to_own_crafts_that_sell : own_auction_outcomes
{
    IReadOnlySet<int> _results = null!;

    void Because() => _results = new ScreenerSellingFilter(null, true).MatchingItems(_evidence,
    [
        Recipe(1, new WorkspaceId(Guid.NewGuid()), _character),
        Recipe(2, _workspace, _outsideCharacter),
        Recipe(3, _workspace, _character),
        Recipe(4, _workspace, _character)
    ], _now);

    [Fact] void should_keep_only_an_observed_recipe_output_with_own_sales() => _results.ShouldEqual(new[] { 3 });

    KnownRecipeObservation Recipe(int itemId, WorkspaceId workspace, CharacterId character) => new(
        Guid.NewGuid(), workspace, character, "addon", "alchemy", null, null, null, _now,
        new(itemId, null, itemId, 1, 1, null, null, null));
}
