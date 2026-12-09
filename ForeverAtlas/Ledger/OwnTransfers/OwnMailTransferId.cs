namespace ForeverAtlas.Ledger.OwnTransfers;

public record OwnMailTransferId(Guid Value) : EventSourceId<Guid>(Value);
