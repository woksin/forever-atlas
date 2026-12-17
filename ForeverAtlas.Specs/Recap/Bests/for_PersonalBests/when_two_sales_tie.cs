using ForeverAtlas.Ledger;
using ForeverAtlas.Ledger.Statement;
using ForeverAtlas.Recap.Bests;

namespace ForeverAtlas.Specs.Recap.Bests.for_PersonalBests;

public class when_two_sales_tie : Specification
{
    static readonly DateTimeOffset _first = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
    SaleBest[] _records = [];

    void Because() => _records = PersonalBests.BestSales([Sale("a", _first), Sale("b", _first.AddDays(1))], _first.AddDays(2));

    [Fact] void should_keep_both_records_with_their_own_dates() =>
        _records.Select(record => (record.LedgerKey, record.At)).ShouldEqual([("b", _first.AddDays(1)), ("a", _first)]);

    static LedgerLine Sale(string key, DateTimeOffset at) =>
        new(key, LedgerOrigin.ManualEntry, Guid.NewGuid(), null, at, CashDirection.Income, LedgerCategory.VendorSale, 5_000, null);
}
