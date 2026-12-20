using ForeverAtlas.Agenda.Lockouts.Attendance;
using ForeverAtlas.Progression.Instances.Splits;
using ForeverAtlas.Specs.Progression.Instances.Splits.for_DungeonSplitGroup.given;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Progression.Instances.Splits.for_DungeonSplitGroup;

public class when_raid_entries_are_retained : dungeon_runs
{
    DungeonSplitGroup _group = null!;

    void Because() => _group = DungeonSplits.Calculate([Run(_first, 100), Run(_second, 120)], [
        new RaidAttendanceEvidence(_first, WorkspaceId.New(), null, [new(_entry, new("Test dungeon", 1, null, null), "entry-1")]),
        new RaidAttendanceEvidence(_second, WorkspaceId.New(), null, [
            new(_entry.AddDays(-1), new("Test dungeon", 1, null, null), "entry-1"),
            new(_entry, new("Test dungeon", 1, null, null))
        ])
    ]).Single();

    [Fact] void should_exclude_only_a_recap_matched_to_a_raid_entry_on_its_own_character() =>
        _group.Runs.Single().CharacterId.ShouldEqual(_second);
}
