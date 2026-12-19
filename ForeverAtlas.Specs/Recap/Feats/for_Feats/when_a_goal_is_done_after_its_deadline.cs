using ForeverAtlas.Goals.Tree;
using ForeverAtlas.Recap.Feats;
using AtlasFeats = ForeverAtlas.Recap.Feats.Feats;

namespace ForeverAtlas.Specs.Recap.Feats.for_Feats;

public class when_a_goal_is_done_after_its_deadline : Specification
{
    static readonly DateTimeOffset _deadline = new(2026, 1, 5, 0, 0, 0, TimeSpan.Zero);
    AtlasFeat _planner = null!;

    void Because() => _planner = AtlasFeats.Evaluate(new(TimeZoneInfo.Utc)
    {
        Goals = [GoalDoneAt(_deadline.AddDays(-1)), GoalDoneAt(_deadline.AddDays(1))],
    }, _deadline.AddDays(2)).Entries.Single(feat => feat.Id == FeatId.Planner);

    [Fact] public void should_only_count_the_earlier_completion() => _planner.Progress.ShouldEqual(1m);

    static AccountGoal GoalDoneAt(DateTimeOffset completedAt) =>
        new(new(Guid.NewGuid()), "Test goal", GoalTarget.Manual, [], _deadline, null, [], _deadline.AddDays(-2), completedAt);
}
