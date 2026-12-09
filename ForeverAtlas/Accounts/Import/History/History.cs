using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ForeverAtlas.Accounts.Import.History;

[ReadModel]
[FromEvent<AccountExportImported>]
[RemovedWith<WorkspaceItemRemoved>]
[RemovedWith<ImportBatchRemovedWithWorkspace>]
public record ImportBatch(
    ImportBatchId Id,
    WorkspaceId WorkspaceId,
    BatchKey BatchKey,
    SourceName SourceName,
    SourceVersion SourceVersion,
    long ExportGeneration,
    DateTimeOffset ExportedAt,
    [SetFromContext<AccountExportImported>(nameof(EventContext.Occurred))] DateTimeOffset ImportedAt,
    int CharacterCount,
    bool IsDemo,
    bool? ViaConnector = null)
{
    public static ISubject<IEnumerable<ImportBatch>> ImportHistory(WorkspaceId workspaceId, IReadModels rm) =>
        rm.Observe<ImportBatch>(batch => batch.WorkspaceId == workspaceId);
}

public class ImportBatchMap : IEntityTypeConfiguration<ImportBatch>
{
    public void Configure(EntityTypeBuilder<ImportBatch> table) => table.ToTable("ImportBatches");
}
