using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Ledger;
using ForeverAtlas.Ledger.AuctionMail;
using ForeverAtlas.Ledger.Entries;
using ForeverAtlas.Ledger.Reconciliation.Candidates;
using ForeverAtlas.Ledger.Statement;

namespace ForeverAtlas.Specs.Ledger.Statement.for_LedgerMath;

public class when_auction_mail_is_imported : Specification
{
    static readonly DateTimeOffset _at = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
    static readonly CharacterId _character = CharacterId.New();
    readonly AuctionMailOutcome _sold = Sale(9500, pending: false, _at);
    readonly AuctionMailOutcome _notice = Sale(9500, pending: true, _at.AddHours(-1));
    readonly AuctionMailOutcome _waiting = Sale(4000, pending: true, _at);
    readonly AuctionMailOutcome _bought = new(Guid.NewGuid(), Guid.NewGuid(), _character, AuctionMailKind.Purchase, "Fixture Ore", 5, 3000, 0, 0, -3000, false, _at);
    readonly LedgerEntry _noted = new(LedgerEntryId.New(), Guid.NewGuid(), null, CashDirection.Income, LedgerCategory.AuctionSale, 9500, _at.AddHours(2), null);
    LedgerStatement _statement = default!;
    ReconciliationView _reconciliation = default!;

    static AuctionMailOutcome Sale(long net, bool pending, DateTimeOffset at) =>
        new(Guid.NewGuid(), Guid.NewGuid(), _character, AuctionMailKind.Sale, "Fixture Cloth", 20, net + 400, 100, 500, net, pending, at);

    void Because()
    {
        AuctionMailOutcome[] mail = [_sold, _notice, _waiting, _bought];
        _statement = LedgerMath.Build(Guid.NewGuid(), [_noted], [], null, null, mail);
        _reconciliation = ReconciliationMath.Build(Guid.NewGuid(), [_noted], [], [], null, mail);
    }

    [Fact] public void should_count_the_net_proceeds_and_the_purchase_cost_only() => _statement.Account.NetCopper.ShouldEqual(9500 + 9500 - 3000);
    [Fact] public void should_list_the_unsettled_notice_as_pending() => _statement.Lines.Single(line => line.Status == LedgerLineStatus.Pending).OriginId.ShouldEqual(_waiting.Id.Value);
    [Fact] public void should_drop_the_notice_of_a_sale_that_has_its_invoice() => _statement.Lines.Any(line => line.OriginId == _notice.Id.Value).ShouldBeFalse();
    [Fact] public void should_suggest_the_manual_entry_for_the_same_sale_as_a_duplicate() => _reconciliation.Candidates.Single().Second.OriginId.ShouldEqual(_sold.Id.Value);
}
