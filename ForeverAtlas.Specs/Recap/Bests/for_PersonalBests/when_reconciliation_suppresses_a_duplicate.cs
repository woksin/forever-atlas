using ForeverAtlas.Ledger;
using ForeverAtlas.Ledger.Entries;
using ForeverAtlas.Ledger.Reconciliation;
using ForeverAtlas.Ledger.Reconciliation.Linking;
using ForeverAtlas.Ledger.Statement;
using ForeverAtlas.Recap.Bests;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Recap.Bests.for_PersonalBests;

public class when_reconciliation_suppresses_a_duplicate : Specification
{
    static readonly DateTimeOffset _at = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly LedgerEntryId _sale = LedgerEntryId.New();
    SaleBest[] _records = [];

    void Because()
    {
        var duplicate = LedgerEntryId.New();
        var reconciliation = new LedgerReconciliation(Guid.NewGuid(), _workspace,
            [new CashFlowLink(Key(_sale), Key(duplicate), _at)], [], []);
        var ledger = LedgerMath.Build(_workspace, [Entry(_sale), Entry(duplicate)], [], null, reconciliation);
        _records = PersonalBests.BestSales(ledger.Lines, _at);
    }

    [Fact] void should_keep_only_the_primary_not_the_suppressed_tied_sale() =>
        _records.Select(record => record.LedgerKey).ShouldEqual([Key(_sale)]);

    LedgerEntry Entry(LedgerEntryId id) => new(id, _workspace, null, CashDirection.Income, LedgerCategory.AuctionSale, 5_000, _at, null, false);

    static string Key(LedgerEntryId id) => $"entry:{id.Value:N}";
}
