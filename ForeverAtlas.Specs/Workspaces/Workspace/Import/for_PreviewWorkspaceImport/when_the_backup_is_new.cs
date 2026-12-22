using Cratis.Types;
using ForeverAtlas.Market.Providers;
using ForeverAtlas.Specs.Infrastructure;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Import;
using ForeverAtlas.Workspaces.Workspace.Import.Previewing;

namespace ForeverAtlas.Specs.Workspaces.Workspace.Import.for_PreviewWorkspaceImport;

public class when_the_backup_is_new : for_WorkspaceImportPlan.given.an_exported_workspace
{
    WorkspaceImportPreview _preview = null!;

    async Task Because() =>
        (await new PreviewWorkspaceImport(Serialized()).Provide(new InMemoryReadModels(), Microsoft.Extensions.Options.Options.Create(BackupJson.Mvc),
            new MarketProviderRegistry([]), new KnownInstancesOf<IWorkspaceBackupSection>(BackupOwnerCatalog.Owners()), CancellationToken.None)).TryGetResult(out _preview!).ShouldBeTrue();

    [Fact]
    public void should_offer_the_restore() => _preview.State.ShouldEqual(WorkspaceImportState.NotImported);
}
