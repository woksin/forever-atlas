using ForeverAtlas.Farming.Routes;
using ForeverAtlas.Farming.Routes.Ranking;

namespace ForeverAtlas.Specs.Farming.Routes.Ranking.for_FarmRouteHeadline;

public class when_evaluating_a_level_horizon : Specification
{
    [Theory]
    [InlineData(20, "forest", 49)]
    [InlineData(55, "summit", null)]
    [InlineData(null, null, null)]
    public void should_report_the_best_eligible_route_until_a_strictly_better_route_unlocks(
        int? level, string? bestRoute, int? bestThroughLevel)
    {
        FarmRouteRanking[] ranking =
        [
            Route(1, "summit", 55, 500),
            Route(2, "foothill", 50, 450),
            Route(3, "forest", 20, 300),
            Route(4, "ridge", 40, 300),
            Route(5, "coast", null, 100),
            Route(6, "cliff", 58, 90)
        ];

        var result = CharacterRanking.Resolve(ranking, level);

        (result.ObservedLevel, result.BestRoute?.RouteId.Value, result.BestThroughLevel)
            .ShouldEqual((level, bestRoute, bestThroughLevel));
    }

    static FarmRouteRanking Route(int rank, string id, int? requiredLevel, long rate) =>
        new(rank, id, id, "", "", requiredLevel, 1, "", rate, "", rate,
            FarmRankingConfidence.PriorOnly, 0, null, null, null, null, 0, null, "test", false);
}
