using System.Text.Json;
using ForeverAtlas.Agenda.Pvp.Backup;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Specs.Agenda.Pvp.Backup.for_PvpBonusWeekNoteSection;

public class when_restoring_a_blank_note : Specification
{
    BackupSectionPlan _plan = null!;

    void Because() => _plan = new PvpBonusWeekNoteSection(null!).Restore(
        JsonSerializer.SerializeToElement(new { resetDate = "2026-01-06", text = "   " }), BackupRestoreContext.FromResolver(WorkspaceId.New(), _ => null));

    [Fact] public void should_refuse_the_import() =>
        _plan.Refusal.ShouldEqual("The PvP bonus week note is not something Forever Atlas would have exported, so nothing was imported.");
}
