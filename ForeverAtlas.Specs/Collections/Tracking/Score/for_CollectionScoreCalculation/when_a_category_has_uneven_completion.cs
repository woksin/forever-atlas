using ForeverAtlas.Collections.Tracking.Score;

namespace ForeverAtlas.Specs.Collections.Tracking.Score.for_CollectionScoreCalculation;

public class when_a_category_has_uneven_completion : Specification
{
    CollectionScore _score = null!;

    void Because() => _score = CollectionScoreCalculation.Calculate([new("mounts", 100, 100), new("companions", 0, 20)],
        CollectionScoreCalculation.ParseWeights("mounts:1,companions:3"));

    [Fact] void should_follow_the_weights() => _score.Percent.ShouldEqual(25d);
    [Fact] void should_show_each_contribution() => (_score.Categories[0].Contribution, _score.Categories[1].Contribution).ShouldEqual((25d, 0d));
}
