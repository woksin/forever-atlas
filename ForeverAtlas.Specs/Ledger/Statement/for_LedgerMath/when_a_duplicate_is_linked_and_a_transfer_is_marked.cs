using ForeverAtlas.Ledger;
using ForeverAtlas.Ledger.Entries;
using ForeverAtlas.Ledger.Reconciliation;
using ForeverAtlas.Ledger.Reconciliation.Linking;
using ForeverAtlas.Ledger.Statement;

namespace ForeverAtlas.Specs.Ledger.Statement.for_LedgerMath;

public class when_a_duplicate_is_linked_and_a_transfer_is_marked : Specification
{
    static readonly DateTimeOffset _at = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
    readonly LedgerEntryId _sale = LedgerEntryId.New();
    readonly LedgerEntryId _again = LedgerEntryId.New();
    readonly LedgerEntryId _move = LedgerEntryId.New();
    LedgerStatement _statement = default!;
    LedgerStatement _afterVoid = default!;

    LedgerEntry Entry(LedgerEntryId id, CashDirection direction, long copper, bool voided = false) =>
        new(id, Guid.NewGuid(), null, direction, LedgerCategory.AuctionSale, copper, _at, null, voided);

    string Key(LedgerEntryId id) => $"entry:{id.Value:N}";

    void Because()
    {
        var reconciliation = new LedgerReconciliation(
            Guid.NewGuid(), Guid.NewGuid(), [new CashFlowLink(Key(_sale), Key(_again), _at)], [], [Key(_move)]);
        _statement = LedgerMath.Build(Guid.NewGuid(), [Entry(_sale, CashDirection.Income, 5000), Entry(_again, CashDirection.Income, 5000), Entry(_move, CashDirection.Expense, 700)], [], null, reconciliation);
        _afterVoid = LedgerMath.Build(Guid.NewGuid(), [Entry(_sale, CashDirection.Income, 5000, voided: true), Entry(_again, CashDirection.Income, 5000)], [], null, reconciliation);
    }

    [Fact] public void should_count_the_sale_once_and_leave_the_transfer_out() => _statement.Account.NetCopper.ShouldEqual(5000);
    [Fact] public void should_keep_the_excluded_lines_listed() => _statement.Lines.Count(line => line.Status != LedgerLineStatus.Counted).ShouldEqual(2);
    [Fact] public void should_count_the_duplicate_again_when_the_primary_is_gone() => _afterVoid.Account.NetCopper.ShouldEqual(5000);
}
