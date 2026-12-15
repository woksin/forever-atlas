using ForeverAtlas.Collections.Tracking.Score;

namespace ForeverAtlas.Specs.Collections.Tracking.Score.for_CollectionScoreCalculation;

public class when_weighting_observed_categories : Specification
{
    CollectionScore _score = null!;

    void Because() => _score = CollectionScoreCalculation.Calculate(
        [new("mounts", 50, 100), new("companions", 10, 20), new("titles", null, null)],
        CollectionScoreCalculation.ParseWeights("mounts:3,companions:1"));

    [Fact] void should_be_the_weighted_mean_of_the_observed_categories() => _score.Percent.ShouldEqual(50d);
    [Fact] void should_list_the_unobserved_category_instead_of_counting_it_as_zero() =>
        _score.Categories.Single(c => c.Kind == "titles").State.ShouldEqual(CollectionScoreCalculation.NotObserved);
}
