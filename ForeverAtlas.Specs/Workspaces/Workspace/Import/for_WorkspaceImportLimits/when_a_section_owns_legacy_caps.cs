using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Specs.Workspaces.Workspace.Import.for_WorkspaceImportLimits;

public class when_a_section_owns_legacy_caps
{
    [Theory]
    [InlineData("dropTargets", 880)]
    [InlineData("gdkpCash", 1450)]
    public void should_place_the_rule_where_the_legacy_cap_sat(string section, int order) =>
        WorkspaceBackupLegacy.CapOrder(section).ShouldEqual(order);

    [Fact]
    public void should_refuse_a_path_that_is_not_a_legacy_cap() =>
        Catch.Exception(() => WorkspaceBackupLegacy.CapOrder("noSuchSection")).ShouldBeOfExactType<InvalidOperationException>();

    [Fact]
    public void should_accept_rules_that_repeat_every_legacy_cap() =>
        Catch.Exception(() => WorkspaceImportLimits.RequireOwnedCaps("gdkpCash", [new(["gdkpCash"], WorkspaceImportLimits.MaxGdkpCash, 1450)])).ShouldBeNull();

    [Fact]
    public void should_refuse_a_release_that_drops_a_legacy_cap() =>
        Catch.Exception(() => WorkspaceImportLimits.RequireOwnedCaps("gdkpCash", [])).ShouldBeOfExactType<InvalidOperationException>();

    [Fact]
    public void should_refuse_a_release_that_changes_the_limit() =>
        Catch.Exception(() => WorkspaceImportLimits.RequireOwnedCaps("gdkpCash", [new(["gdkpCash"], WorkspaceImportLimits.MaxGdkpCash + 1, 1450)]))
            .ShouldBeOfExactType<InvalidOperationException>();

    [Fact]
    public void should_refuse_a_release_that_moves_the_order() =>
        Catch.Exception(() => WorkspaceImportLimits.RequireOwnedCaps("gdkpCash", [new(["gdkpCash"], WorkspaceImportLimits.MaxGdkpCash, 1451)]))
            .ShouldBeOfExactType<InvalidOperationException>();
}
