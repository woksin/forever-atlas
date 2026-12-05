using ForeverAtlas.Ledger.OwnTransfers;

namespace ForeverAtlas.Workspaces.Workspace.Exporting;

/// <summary>A completed transfer with references to the workspace backup's character identities.</summary>
public record OwnMailTransferExport(Guid Sender, Guid Recipient, OwnMailReceipt Receipt)
{
    internal static OwnMailTransferExport From(OwnMailTransfer transfer) =>
        new(transfer.Sender.Value, transfer.Recipient.Value, transfer.Receipt);
}
