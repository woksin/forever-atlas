using ForeverAtlas.Ledger;
using ForeverAtlas.Ledger.Statement;
using ForeverAtlas.Recap.Bests;

namespace ForeverAtlas.Specs.Recap.Bests.for_PersonalBests;

public class when_finished_weeks_have_different_net_gold : Specification
{
    static readonly DateTimeOffset _monday = new(2026, 1, 5, 0, 0, 0, TimeSpan.FromHours(2));
    WeekGoldBest[] _records = [];

    void Because() => _records = PersonalBests.BestWeeks([
        Line(_monday.AddMinutes(-10), 8_000),
        Line(_monday.AddDays(-2), -2_000),
        Line(_monday.AddMinutes(10), 5_000),
        Line(_monday.AddDays(1), 50_000, sample: true),
        Line(_monday.AddDays(7), 100_000)
    ], TimeZoneInfo.CreateCustomTimeZone("fixture", _monday.Offset, "fixture", "fixture"), _monday.AddDays(8));

    [Fact] void should_keep_the_best_finished_week_with_its_start_and_close_dates() =>
        _records.Single().ShouldEqual(new WeekGoldBest(new("2025-12-29"), _monday, 6_000));

    static LedgerLine Line(DateTimeOffset at, long copper, bool sample = false) =>
        new(Guid.NewGuid().ToString(), LedgerOrigin.ManualEntry, Guid.NewGuid(), null, at,
            copper > 0 ? CashDirection.Income : CashDirection.Expense, LedgerCategory.Other, copper, null, IsSample: sample);
}
