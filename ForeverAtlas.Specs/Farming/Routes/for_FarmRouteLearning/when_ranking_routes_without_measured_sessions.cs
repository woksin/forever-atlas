using ForeverAtlas.Farming.Routes.Ranking;

namespace ForeverAtlas.Specs.Farming.Routes.for_FarmRouteLearning;

public class when_ranking_routes_without_measured_sessions : Specification
{
    IEnumerable<FarmRouteRanking> _result = [];

    void Because() => _result = FarmRouteLearning.Rank([]);

    [Fact] void should_state_the_benchmark_default_for_every_route() =>
        _result.ShouldEachConformTo(route => route.StatedDefaults!.Count() == 1);

    [Fact] void should_state_nothing_when_sessions_replace_the_benchmark() =>
        FarmRouteLearning.StatedDefaultsOf(2, false).ShouldBeEmpty();
}
