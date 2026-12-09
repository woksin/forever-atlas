namespace ForeverAtlas.Ledger;

public record LedgerEntryId(Guid Value) : EventSourceId<Guid>(Value), IGeneratable<LedgerEntryId>
{
    public static readonly LedgerEntryId NotSet = new(Guid.Empty);

    public static LedgerEntryId New() => new(Guid.NewGuid());

    public static implicit operator LedgerEntryId(Guid value) => new(value);
}
