using System.Text.Json;
using ForeverAtlas.Agenda.PlayWindows.Backup;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Specs.Agenda.PlayWindows.Backup.for_PlayWindowsSection;

public class when_restoring_a_null_window : Specification
{
    BackupSectionPlan _plan = null!;

    void Because() => _plan = new PlayWindowsSection(null!).Restore(
        JsonSerializer.SerializeToElement(new object?[] { null }), BackupRestoreContext.FromResolver(WorkspaceId.New(), _ => null));

    [Fact] public void should_refuse_the_import() =>
        _plan.Refusal.ShouldEqual("The play windows is not something Forever Atlas would have exported, so nothing was imported.");
}
