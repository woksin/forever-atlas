using System.Text.Json;
using ForeverAtlas.Agenda.EventPrep.Backup;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Specs.Agenda.EventPrep.Backup.for_PrepWindowsSection;

public class when_restoring_two_windows_with_one_id : Specification
{
    BackupSectionPlan _plan = null!;

    void Because()
    {
        var id = Guid.NewGuid();
        var details = new { title = "Raid", startsAt = "2026-02-01T18:00:00Z", endsAt = "2026-02-01T21:00:00Z", place = "Karazhan", leadHours = 2, itemIds = new[] { 1 } };
        _plan = new PrepWindowsSection(null!).Restore(
            JsonSerializer.SerializeToElement(new[] { new { id, details }, new { id, details } }), BackupRestoreContext.FromResolver(WorkspaceId.New(), _ => null));
    }

    [Fact] public void should_refuse_the_import() =>
        _plan.Refusal.ShouldEqual("The event prep window section is not something Forever Atlas would have exported, so nothing was imported.");
}
