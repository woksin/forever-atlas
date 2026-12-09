using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Specs.Workspaces.Workspace.Import.for_WorkspaceBackupSectionOrder;

public class when_the_backup_catalog_breaks_a_rule
{
    static readonly string[] AllLegacy = [.. WorkspaceBackupLegacy.CoreNames, .. WorkspaceBackupLegacy.ReleasableNames];

    [Fact]
    void should_refuse_a_name_of_the_envelope() =>
        Throws([BackupSections.Section("accountExports", new(5, 5))], AllLegacy).ShouldBeOfExactType<InvalidOperationException>();

    [Fact]
    void should_refuse_a_released_name_without_an_owner() =>
        Throws([], AllLegacy.Where(name => name != "dropTargets")).ShouldBeOfExactType<InvalidOperationException>();

    [Fact]
    void should_refuse_a_released_group_member_whose_partners_are_still_central() =>
        Throws([BackupSections.Section("farmSessions", new(480, 520))], AllLegacy.Where(name => name != "farmSessions")).ShouldBeOfExactType<InvalidOperationException>();

    [Fact]
    void should_refuse_a_shadowing_section_off_its_legacy_position() =>
        Throws([BackupSections.Section("dropTargets", new(20, 71))], AllLegacy).ShouldBeOfExactType<InvalidOperationException>();

    [Theory]
    [InlineData(90)]
    [InlineData(100)]
    void should_refuse_a_restore_at_or_before_its_dependency(int restore) =>
        Throws([BackupSections.Section("first", new(100, 100)), BackupSections.Section("second", new(restore, 110), "first")], AllLegacy)
            .ShouldBeOfExactType<InvalidOperationException>();

    [Fact]
    void should_refuse_a_restore_at_or_before_a_legacy_dependency() =>
        Throws([BackupSections.Section("late", new(180, 600), "accountGoals")], AllLegacy).ShouldBeOfExactType<InvalidOperationException>();

    static Exception? Throws(IWorkspaceBackupSection[] sections, IEnumerable<string> central) =>
        Catch.Exception(() => WorkspaceBackupSectionOrder.OrderSections(sections, central));
}
