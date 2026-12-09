using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Ledger.OwnTransfers;

/// <summary>Both ends of one own-character mail transfer were observed, including pickup of all its contents.</summary>
[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("own-mail-transfer-completed")]
public record OwnMailTransferCompleted(WorkspaceId WorkspaceId, CharacterId Sender, CharacterId Recipient, OwnMailReceipt Receipt)
{
    internal EventForEventSourceId OnStream() => new(
        ObservationIdentifier.For("own-mail-transfer", WorkspaceId, Receipt.RecordId), this);
}

public record OwnMailItem(int ItemId, int Quantity);

/// <summary>Only completed pickup evidence crosses the addon import boundary.</summary>
public record OwnMailReceipt(string RecordId, DateTimeOffset SentAt, DateTimeOffset CompletedAt, long Copper, OwnMailItem[] Items)
{
    internal const int MaximumRecords = 64;
    internal const int MaximumItems = ObservedOutgoingMail.MaximumItems;

    internal bool IsValid() => ValidRecordId() && WasCollectedInTime() && HasContents();

    bool ValidRecordId() =>
        RecordId is { Length: > 8 and <= 64 } && RecordId.StartsWith("fa-sent-", StringComparison.Ordinal) &&
        RecordId.AsSpan(8).IndexOfAnyExcept("0123456789abcdef") < 0;

    bool WasCollectedInTime() =>
        SentAt > DateTimeOffset.UnixEpoch && CompletedAt > SentAt && CompletedAt - SentAt <= ExportedOutgoingMail.Retention;

    bool HasContents() => Copper is >= 0 and <= int.MaxValue && Items is { Length: <= MaximumItems } &&
        (Copper > 0 || Items.Length > 0) && Items.All(item => item is { ItemId: > 0, Quantity: > 0 });
}

[ReadModel]
public record OwnMailTransfer(OwnMailTransferId Id, WorkspaceId WorkspaceId, CharacterId Sender, CharacterId Recipient, OwnMailReceipt Receipt)
{
    public static OwnMailTransfer Reduce(OwnMailTransferCompleted completed, OwnMailTransfer? current, EventContext context) =>
        current ?? new(new(Guid.Parse(context.EventSourceId.Value)), completed.WorkspaceId, completed.Sender, completed.Recipient, completed.Receipt);

    public static OwnMailTransfer? Reduce(WorkspaceItemRemoved removed, OwnMailTransfer? current) => null;
    public static OwnMailTransfer? Reduce(OwnMailTransferRemovedWithWorkspace removed, OwnMailTransfer? current) => null;
}
