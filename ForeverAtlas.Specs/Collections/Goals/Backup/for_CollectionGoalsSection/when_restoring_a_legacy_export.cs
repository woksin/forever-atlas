using System.Text.Json;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Collections.Goals.Backup;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Specs.Collections.Goals.Backup.for_CollectionGoalsSection;

public class when_restoring_a_legacy_export : Specification
{
    BackupSectionPlan _restore = null!;

    void Because()
    {
        var value = JsonSerializer.SerializeToElement(new object[]
        {
            new { kind = 0, collectibleId = 100, blockMinutes = 30, sharedRun = (int?)null, manuallyAcquiredAt = "2031-06-01T10:00:00+00:00" },
            new { kind = 1, collectibleId = 200, blockMinutes = 30, sharedRun = (int?)null, manuallyAcquiredAt = (string?)null }
        });
        _restore = new CollectionGoalsSection(Substitute.For<IReadModels>()).Restore(value, BackupRestoreContext.FromResolver(WorkspaceId.New(), _ => null));
    }

    [Fact] public void should_record_a_mark_after_the_goal_it_belongs_to() => _restore.Events.Count.ShouldEqual(3);
    [Fact] public void should_count_goals_not_events_in_the_summary_row() => _restore.Summaries!.Single().Restored.ShouldEqual(2);
    [Fact] public void should_skip_nothing() => _restore.Summaries!.Single().Skipped.ShouldEqual(0);
    [Fact] public void should_stamp_the_mark_when_it_was_made() => _restore.Events[1].Occurred.ShouldEqual(DateTimeOffset.Parse("2031-06-01T10:00:00+00:00"));
}
