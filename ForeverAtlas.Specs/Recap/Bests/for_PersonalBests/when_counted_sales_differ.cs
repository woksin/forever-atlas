using ForeverAtlas.Ledger;
using ForeverAtlas.Ledger.Statement;
using ForeverAtlas.Recap.Bests;

namespace ForeverAtlas.Specs.Recap.Bests.for_PersonalBests;

public class when_counted_sales_differ : Specification
{
    static readonly DateTimeOffset _sold = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
    readonly Guid _winner = Guid.NewGuid();
    SaleBest[] _records = [];

    void Because() => _records = PersonalBests.BestSales([
        new("sale", LedgerOrigin.ManualEntry, _winner, null, _sold, CashDirection.Income, LedgerCategory.AuctionSale, 5_000, null),
        new("smaller", LedgerOrigin.ManualEntry, Guid.NewGuid(), null, _sold.AddDays(1), CashDirection.Income, LedgerCategory.VendorSale, 3_000, null),
        new("reward", LedgerOrigin.ManualEntry, Guid.NewGuid(), null, _sold, CashDirection.Income, LedgerCategory.QuestReward, 10_000, null),
        new("pending", LedgerOrigin.AuctionMail, Guid.NewGuid(), null, _sold, CashDirection.Income, LedgerCategory.AuctionSale, 20_000, null, Status: LedgerLineStatus.Pending)
    ], _sold.AddDays(2));

    [Fact] void should_keep_the_largest_counted_sale_with_its_source_and_date() =>
        _records.Single().ShouldEqual(new SaleBest("sale", _winner, null, _sold, 5_000));
}
