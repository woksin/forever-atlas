using ForeverAtlas.Groups.Splits;
using ForeverAtlas.Groups.Splits.Payouts;
using ForeverAtlas.Ledger;
using ForeverAtlas.Ledger.Entries;
using ForeverAtlas.Ledger.GroupSplits;
using Microsoft.Extensions.Time.Testing;

namespace ForeverAtlas.Specs.Groups.Splits.Payouts;

public class when_correcting_a_sent_payout : Specification
{
    [Fact]
    public void should_record_one_expense_and_only_void_it_when_unmarked()
    {
        var split = SplitScenario.Create();
        var workspace = SplitScenario.Workspace(split);
        var clock = new FakeTimeProvider(SplitScenario.Time);
        var mark = new MarkGroupSplitPayoutSent(split.WorkspaceId, split.Id, 2, 33_334);
        mark.Handle(workspace, split, clock).TryGetResult(out var events).ShouldBeTrue();
        var ledgerFact = events!.Single(entry => entry.Event is GroupSplitPayoutRecordedInLedger);
        var context = EventContext.EmptyWithEventSourceId(ledgerFact.EventSourceId);
        var ledger = LedgerEntry.Reduce((GroupSplitPayoutRecordedInLedger)ledgerFact.Event, null, context);
        ledger.Direction.ShouldEqual(CashDirection.Expense);
        ledger.Category.ShouldEqual(LedgerCategory.GroupSplitPayout);
        ledger.Amount.Value.ShouldEqual(33_334L);
        split = GroupSplit.Reduce(events!.Select(entry => entry.Event).OfType<GroupSplitPayoutMarkedSent>().Single(), split)!;
        mark.Handle(workspace, split, clock).TryGetResult(out var retry).ShouldBeTrue();
        retry!.ShouldBeEmpty();
        new UnmarkGroupSplitPayout(split.WorkspaceId, split.Id, 2).Handle(workspace, split).TryGetResult(out var correction).ShouldBeTrue();
        var voidFact = correction!.Single(entry => entry.Event is GroupSplitPayoutVoidedInLedger);
        voidFact.EventSourceId.ShouldEqual(ledgerFact.EventSourceId);
        LedgerEntry.Reduce((GroupSplitPayoutVoidedInLedger)voidFact.Event, ledger)!.IsVoided.ShouldBeTrue();
    }
}
