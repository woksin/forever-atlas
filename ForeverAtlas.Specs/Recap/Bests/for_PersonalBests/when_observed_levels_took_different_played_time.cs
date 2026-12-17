using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Leveling.PlayedTime;
using ForeverAtlas.Recap.Bests;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Recap.Bests.for_PersonalBests;

public class when_observed_levels_took_different_played_time : Specification
{
    static readonly DateTimeOffset _first = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
    readonly CharacterId _character = CharacterId.New();
    LevelBest[] _records = [];

    void Because()
    {
        var now = _first.AddDays(4);
        var played = new CharacterPlayedTime(_character, WorkspaceId.New(), new("account"), now,
            [Played(10, 600, 0), Played(11, 1_700, 1), Played(12, 2_000, 2), Played(12, 2_100, 3, onLevel: 160), Played(14, 2_200, 4)]);
        _records = PersonalBests.FastestLevels([played], now);
    }

    [Fact] void should_choose_the_fastest_complete_level_with_its_observation_date() =>
        _records.Single().ShouldEqual(new LevelBest(_character, 11, _first.AddDays(2), 300));

    static ObservedProgressSnapshot Played(int level, long total, int days, long onLevel = 60) =>
        new($"sample-{days}", ProgressSnapshotReason.Played, _first.AddDays(days), Level: level, TotalPlayedSeconds: total, LevelPlayedSeconds: onLevel);
}
