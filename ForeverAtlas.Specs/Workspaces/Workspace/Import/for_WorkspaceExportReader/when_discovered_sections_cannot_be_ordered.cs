using Cratis.Types;
using ForeverAtlas.Specs.Workspaces.Workspace.Import.for_WorkspaceBackupSectionOrder;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Exporting;

namespace ForeverAtlas.Specs.Workspaces.Workspace.Import.for_WorkspaceExportReader;

public class when_discovered_sections_cannot_be_ordered
{
    [Theory]
    [InlineData("first", null, "FIRST", null, typeof(ArgumentException))]
    [InlineData("first", null, "accountExports", null, typeof(InvalidOperationException))]
    [InlineData("first", null, "second", "missing", typeof(InvalidOperationException))]
    [InlineData("first", "SECOND", "second", "FIRST", typeof(InvalidOperationException))]
    public async Task should_reject_the_catalog_before_reading_workspace_data(
        string firstName, string? firstDependency, string secondName, string? secondDependency, Type exceptionType)
    {
        var registered = new[] { Section(firstName, firstDependency), Section(secondName, secondDependency) };
        var reader = new WorkspaceExportReader(null!, null!, TimeProvider.System, BackupJson.Options, new KnownInstancesOf<IWorkspaceBackupSection>(BackupOwnerCatalog.With(registered)));

        var error = await Catch.Exception(() => reader.OverLimitAsync(Guid.NewGuid(), TestContext.Current.CancellationToken));

        (error?.GetType()).ShouldEqual(exceptionType);
    }

    static IWorkspaceBackupSection Section(string name, string? dependency) =>
        BackupSections.Section(name, new(600, 600), dependency is null ? [] : [dependency]);
}
