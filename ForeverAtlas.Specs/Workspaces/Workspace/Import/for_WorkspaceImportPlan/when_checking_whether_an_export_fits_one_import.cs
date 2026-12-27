using System.Text;
using System.Text.Json;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Exporting;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Specs.Workspaces.Workspace.Import.for_WorkspaceImportPlan;

public class when_checking_whether_an_export_fits_one_import : given.an_exported_workspace
{
    [Theory]
    [InlineData(1, false)]
    [InlineData(WorkspaceImportLimits.MaxEvents + 1, true)]
    public void should_agree_with_a_section_that_refuses_before_it_adds_events(int events, bool exceeds)
    {
        var section = new given.a_scripted_backup_section("scriptedA") { EventsAskedFor = events };
        var export = _export with { FeatureSections = new(_export.FeatureSections, _export.FeatureSections.Comparer) };
        export.FeatureSections[section.Name] = JsonSerializer.SerializeToElement(new[] { 1 });
        var document = WorkspaceImportFile.Read(Encoding.UTF8.GetString(WorkspaceBackupFile.Encode(export, Options)), Options, out _, BackupOwnerCatalog.With([section]));

        WorkspaceImportPlan.ExceedsEventBudget(document!, null).ShouldEqual(exceeds);
    }
}
