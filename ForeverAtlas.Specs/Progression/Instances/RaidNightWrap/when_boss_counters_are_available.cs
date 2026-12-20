using ForeverAtlas.Agenda.Lockouts.BossAttempts;
using ForeverAtlas.Progression.Instances.RaidNightWrap;
using ForeverAtlas.Specs.Progression.Instances.RaidNightWrap.given;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Progression.Instances.RaidNightWrap;

public class when_boss_counters_are_available : a_raid_night
{
    static readonly DateTimeOffset _fileModifiedAt = _entry.AddDays(2);
    BossAttemptRecord _boss = null!;
    RaidNightBossSnapshot _snapshot = null!;

    void Establish() => _boss = new(_night.CharacterId, WorkspaceId.New(),
        new("candidate-0", _fileModifiedAt, [new(null, "1", "normal", 2, 3, null, null)]), null);

    void Because() => _snapshot = RaidNightWrapSummary.From([_night], [_boss]).Single().BossSnapshots.Single();

    [Fact] void should_date_cumulative_counters_from_the_imported_file_not_the_raid_night() =>
        (_snapshot.FileModifiedAt, _snapshot.Counters.Single().Kills, _snapshot.Counters.Single().Wipes)
            .ShouldEqual((_fileModifiedAt, (int?)2, (int?)3));
}
