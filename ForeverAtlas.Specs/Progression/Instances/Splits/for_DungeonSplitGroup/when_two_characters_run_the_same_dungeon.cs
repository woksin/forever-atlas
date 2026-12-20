using ForeverAtlas.Progression.Instances.Splits;
using ForeverAtlas.Specs.Progression.Instances.Splits.for_DungeonSplitGroup.given;

namespace ForeverAtlas.Specs.Progression.Instances.Splits.for_DungeonSplitGroup;

public class when_two_characters_run_the_same_dungeon : dungeon_runs
{
    DungeonSplitGroup[] _groups = [];

    void Because() => _groups = [.. DungeonSplits.Calculate([
        Run(_first, 100, encounters: [Encounter(1, "start", 10), Encounter(1, "end", 30), Encounter(2, "start", 45), Encounter(2, "end", 75)]),
        Run(_second, 140, encounters: [Encounter(1, "start", 10), Encounter(1, "end", 50), Encounter(2, "start", 65), Encounter(2, "end", 85)], deaths: 2)
    ], [])];

    [Fact] void should_combine_both_characters_in_one_group() => _groups.Single().Runs.Select(run => run.CharacterId).ShouldEqual([_first, _second]);

    [Fact] void should_show_the_fastest_clear() => _groups.Single().BestClearSeconds.ShouldEqual(100d);

    [Fact] void should_average_the_two_middle_clears_for_the_median() => _groups.Single().MedianClearSeconds.ShouldEqual(120d);

    [Fact] void should_show_the_slower_runs_delta() => _groups.Single().Runs.Single(run => run.CharacterId == _second).DeltaSeconds.ShouldEqual(40d);

    [Fact] void should_measure_from_the_previous_boss_end_and_compare_that_same_segment() =>
        _groups.Single().Runs.Single(run => run.CharacterId == _second).BossSplits[1]
            .ShouldEqual(new DungeonBossSplit(2, "Boss 1", "Boss 2", 35, -10));

    [Fact] void should_keep_the_observed_deaths_on_their_run() =>
        _groups.Single().Runs.Single(run => run.CharacterId == _second).ObservedDeaths.ShouldEqual(2);
}
