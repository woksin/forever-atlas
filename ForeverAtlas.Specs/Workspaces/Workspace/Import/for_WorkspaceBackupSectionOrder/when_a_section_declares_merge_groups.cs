using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Specs.Workspaces.Workspace.Import.for_WorkspaceBackupSectionOrder;

public class when_a_section_declares_merge_groups
{
    // The real own-mail registration: restore only, reported as not merged, no groups.
    [Fact]
    public void should_register_the_not_merged_own_mail_section_without_groups() =>
        Throws(new ForeverAtlas.Ledger.OwnTransfers.Backup.OwnMailTransfersSection(Substitute.For<Cratis.Chronicle.ReadModels.IReadModels>())).ShouldBeNull();

    [Fact]
    public void should_refuse_a_not_merged_section_that_declares_groups()
    {
        var section = Ungrouped("fresh", new(600, -1, NotMerged: 20));
        section.MergeGroups = [new("fresh", BackupMergeGroupKind.Entries)];

        Throws(section).ShouldBeOfExactType<InvalidOperationException>();
    }

    [Fact]
    public void should_refuse_a_section_with_groups_but_no_compare_slot() =>
        Throws(BackupSections.Section("fresh", new(600, -1))).ShouldBeOfExactType<InvalidOperationException>();

    [Fact]
    public void should_refuse_a_section_without_groups_that_is_neither_compared_centrally_nor_not_merged() =>
        Throws(Ungrouped("fresh", new(600, 600))).ShouldBeOfExactType<InvalidOperationException>();

    [Fact]
    public void should_refuse_a_centrally_compared_section_that_declares_groups()
    {
        var section = BackupSections.Section("farmSessions", WorkspaceBackupLegacy.Of("farmSessions"));
        section.MergeGroups = [new("farmSessions", BackupMergeGroupKind.Entries)];

        Throws(section, WorkspaceBackupLegacy.ReleasableNames.Where(name => name != "farmSessions")).ShouldBeOfExactType<InvalidOperationException>();
    }

    static BackupSections.CatalogSection Ungrouped(string name, WorkspaceBackupPosition position)
    {
        var section = BackupSections.Section(name, position);
        section.MergeGroups = [];
        return section;
    }

    static Exception? Throws(IWorkspaceBackupSection section, IEnumerable<string>? central = null) =>
        Catch.Exception(() => WorkspaceBackupSectionOrder.OrderSections([section], [.. BackupSections.Central, .. central ?? WorkspaceBackupLegacy.ReleasableNames]));
}
