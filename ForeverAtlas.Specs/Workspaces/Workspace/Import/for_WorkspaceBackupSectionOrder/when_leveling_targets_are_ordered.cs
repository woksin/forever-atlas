using ForeverAtlas.Progression.Leveling.Backup;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Specs.Workspaces.Workspace.Import.for_WorkspaceBackupSectionOrder;

public class when_leveling_targets_are_ordered : Specification
{
    IWorkspaceBackupSection[] _ordered = [];

    void Because() => _ordered = WorkspaceBackupSectionOrder.OrderSections(BackupOwnerCatalog.Owners(), WorkspaceImportFile.HandledSections);

    [Fact] void should_keep_the_section_in_the_catalog() => _ordered.Single(section => section.Name == "levelingTargets").ShouldBeOfExactType<LevelingTargetsSection>();

    // Restore between levelingPreferences (250) and accessibilityPreferences (270); compare between rosterPlans (200) and accountGoals (220);
    // admission between talentPlans (10) and rosterPlans (30); validation after the turn-ins shape check (10).
    [Fact] void should_run_where_the_legacy_code_ran_it() => _ordered.Single(section => section.Name == "levelingTargets").Position.ShouldEqual(new WorkspaceBackupPosition(260, 210, 20, 20, -1));
}
