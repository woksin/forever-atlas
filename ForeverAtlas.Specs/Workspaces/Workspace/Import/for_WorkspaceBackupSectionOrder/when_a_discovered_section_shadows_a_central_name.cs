using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Specs.Workspaces.Workspace.Import.for_WorkspaceBackupSectionOrder;

public class when_a_discovered_section_shadows_a_central_name : Specification
{
    string[] _ordered = [];

    void Because() => _ordered = [.. WorkspaceBackupSectionOrder.OrderSections(
        [
            BackupSections.Section("dropTargets", new(20, 70)),
            BackupSections.Section("fresh", new(600, 600))
        ],
        [.. BackupSections.Central, .. WorkspaceBackupLegacy.ReleasableNames]).Select(section => section.Name)];

    [Fact] void should_leave_the_central_name_to_the_legacy_code() => _ordered.ShouldEqualInOrder("fresh");
}
