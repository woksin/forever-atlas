using ForeverAtlas.Progression.Instances.Splits;
using ForeverAtlas.Specs.Progression.Instances.Splits.for_DungeonSplitGroup.given;

namespace ForeverAtlas.Specs.Progression.Instances.Splits.for_DungeonSplitGroup;

public class when_a_timing_boundary_is_missing : dungeon_runs
{
    [Theory]
    [InlineData("start")]
    [InlineData("end")]
    void should_not_infer_a_split_from_an_unpaired_encounter(string observedPhase)
    {
        var group = DungeonSplits.Calculate([Run(_first, 100, encounters: [Encounter(1, observedPhase, 10)])], []).Single();

        group.Runs.Single().BossSplits.Single().Seconds.ShouldBeNull();
    }

    [Theory]
    [InlineData("Test dungeon", null)]
    [InlineData(null, 10d)]
    void should_keep_incomplete_runs_visible_without_treating_them_as_best(string? name, double? clearSeconds)
    {
        var runs = DungeonSplits.Calculate([Run(_first, 100), Run(_second, clearSeconds, name)], [])
            .SelectMany(group => group.Runs).ToArray();

        runs.Select(run => (run.CharacterId, run.ClearSeconds, run.IsBest))
            .ShouldEqual([(_first, (double?)100, true), (_second, null, false)]);
    }
}
