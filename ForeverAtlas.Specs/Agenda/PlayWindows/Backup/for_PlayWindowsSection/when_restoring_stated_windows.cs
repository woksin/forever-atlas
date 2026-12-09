using System.Text.Json;
using ForeverAtlas.Agenda.PlayWindows.Backup;
using ForeverAtlas.Agenda.PlayWindows.Setting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Specs.Agenda.PlayWindows.Backup.for_PlayWindowsSection;

public class when_restoring_stated_windows : Specification
{
    BackupSectionPlan _plan = null!;

    void Because() => _plan = new PlayWindowsSection(null!).Restore(
        JsonSerializer.SerializeToElement(new[] { new { weekday = 2, startMinute = 1200, minutes = 120 }, new { weekday = 1, startMinute = 600, minutes = 60 } }),
        BackupRestoreContext.FromResolver(WorkspaceId.New(), _ => null));

    [Fact] public void should_set_the_whole_week_in_one_event() => _plan.Events.Count.ShouldEqual(1);
    [Fact] public void should_set_the_windows_in_weekday_order() => ((PlayWindowsSet)_plan.Events[0].Event).Windows[0].Weekday.ShouldEqual(1);
    [Fact] public void should_count_the_windows_in_the_summary() => _plan.Summaries!.Single().Restored.ShouldEqual(2);
}
