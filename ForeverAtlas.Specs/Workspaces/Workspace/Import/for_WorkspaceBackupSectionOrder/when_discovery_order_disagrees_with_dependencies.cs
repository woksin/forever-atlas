using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Specs.Workspaces.Workspace.Import.for_WorkspaceBackupSectionOrder;

public class when_discovery_order_disagrees_with_dependencies : Specification
{
    IWorkspaceBackupSection[] _sections = [];
    IWorkspaceBackupSection[] _ordered = [];

    void Establish() => _sections =
    [
        Section("independent", 10),
        Section("AConsumer", 30, "zprerequisite"),
        Section("ZPrerequisite", 20, "accountExports", "characterIdentities", "characterIdentityDecisions")
    ];

    void Because() => _ordered = WorkspaceBackupSectionOrder.OrderSections(BackupOwnerCatalog.With(_sections), WorkspaceImportFile.HandledSections);

    [Fact]
    void should_place_dependencies_first_and_break_ties_by_ordinal_name() =>
        _ordered.Where(_sections.Contains).Select(section => section.Name).ShouldEqualInOrder("ZPrerequisite", "AConsumer", "independent");

    static IWorkspaceBackupSection Section(string name, int restore, params string[] dependencies) =>
        BackupSections.Section(name, new(restore, restore), dependencies);
}
