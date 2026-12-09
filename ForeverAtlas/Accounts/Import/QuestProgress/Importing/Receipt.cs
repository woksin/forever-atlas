using ForeverAtlas.Workspaces.Workspace.Deletion;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Accounts.Import.QuestProgress.Importing;

[OwnedBy(EventOwnership.ViaSource)]
[EventType("quest-progress-import-recorded")]
public record QuestProgressImportRecorded;

/// <summary>Idempotency receipt for undated quest imports, not an account snapshot or an observation.</summary>
[ReadModel]
public record QuestProgressImportReceipt(ImportBatchId Id)
{
    public static QuestProgressImportReceipt Reduce(QuestProgressImportRecorded recorded, QuestProgressImportReceipt? current, EventContext context) =>
        new(new ImportBatchId(Guid.Parse(context.EventSourceId.Value)));

    public static QuestProgressImportReceipt? Reduce(WorkspaceItemRemoved removed, QuestProgressImportReceipt? current) => null;
    public static QuestProgressImportReceipt? Reduce(ImportBatchRemovedWithWorkspace removed, QuestProgressImportReceipt? current) => null;
}
