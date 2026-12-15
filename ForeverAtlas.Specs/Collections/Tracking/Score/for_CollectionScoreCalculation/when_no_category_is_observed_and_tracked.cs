using ForeverAtlas.Collections.Tracking.Score;

namespace ForeverAtlas.Specs.Collections.Tracking.Score.for_CollectionScoreCalculation;

public class when_no_category_is_observed_and_tracked : Specification
{
    CollectionScore _score = null!;

    void Because() => _score = CollectionScoreCalculation.Calculate([new("mounts", 5, 10), new("titles", null, null)],
        CollectionScoreCalculation.ParseWeights("mounts:0"));

    [Fact] void should_have_no_score() => _score.Percent.ShouldBeNull();
    [Fact] void should_not_track_the_category_with_zero_weight() =>
        _score.Categories.Single(c => c.Kind == "mounts").State.ShouldEqual(CollectionScoreCalculation.NotTracked);
}
