using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Ledger;
using ForeverAtlas.Ledger.Entries.Recording;
using ForeverAtlas.Ledger.Entries.Recording.Demo;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;

namespace ForeverAtlas.Specs.Ledger.Entries.Recording.Demo.for_LedgerEntriesDemoSeed;

public class when_seeding_the_demo : a_demo_seed_context
{
    EventForEventSourceId[] _events = [];

    async Task Because() => _events = [.. await new LedgerEntriesDemoSeed().Seed(context)];

    [Fact] public void should_sit_after_the_profession_cooldown_and_before_the_drop_target() =>
        new LedgerEntriesDemoSeed().Position.ShouldEqual(520);

    [Fact] public void should_record_the_sale_then_the_training_fee_in_that_order() =>
        _events.Select(entry => ((LedgerEntryRecorded)entry.Event).Description).ShouldEqual(["Sample sale proceeds", "Sample training fee"]);

    [Fact] public void should_record_the_sale_as_income_for_the_tailor() =>
        Entry(0).ShouldEqual(new LedgerEntryRecorded(workspace, context.Character(DemoAccountFixture.Aster),
            CashDirection.Income, LedgerCategory.AuctionSale, 45_000, export.ExportedAt.AddDays(-1), "Sample sale proceeds"));

    [Fact] public void should_record_the_fee_as_expense_for_the_courier() =>
        Entry(1).ShouldEqual(new LedgerEntryRecorded(workspace, context.Character(DemoAccountFixture.Ember),
            CashDirection.Expense, LedgerCategory.Training, 12_000, export.ExportedAt.AddDays(-2), "Sample training fee"));

    [Fact] public void should_give_each_entry_its_own_derived_source() =>
        _events.Select(entry => entry.EventSourceId.ToString()).ShouldEqual(
            [context.IdFor("ledger-entry", "sample-sale").ToString(), context.IdFor("ledger-entry", "sample-training").ToString()]);

    LedgerEntryRecorded Entry(int index) => (LedgerEntryRecorded)_events[index].Event;
}
