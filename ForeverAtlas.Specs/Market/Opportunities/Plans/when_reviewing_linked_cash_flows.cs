using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Ledger;
using ForeverAtlas.Ledger.Reconciliation;
using ForeverAtlas.Ledger.Statement;
using ForeverAtlas.Ledger.Trades;
using ForeverAtlas.Market;
using ForeverAtlas.Market.Opportunities.Plans;
using ForeverAtlas.Market.Opportunities.Plans.Outcomes;
using ForeverAtlas.Market.Opportunities.Plans.Unlinking;
using ForeverAtlas.Market.Portfolio;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Exporting;

namespace ForeverAtlas.Specs.Market.Opportunities.Plans;

public class when_reviewing_linked_cash_flows : Specification
{
    static readonly DateTimeOffset _now = new(2026, 8, 1, 0, 0, 0, TimeSpan.Zero);
    static readonly CharacterId _owner = new(Guid.NewGuid());
    static readonly WorkspaceId _workspace = new(Guid.NewGuid());
    static readonly string _sale = CashFlowKeys.Mail(Guid.NewGuid());
    static readonly string _buy = CashFlowKeys.Trade(Guid.NewGuid(), 0);
    static readonly string _unlinked = CashFlowKeys.Trade(Guid.NewGuid(), 1);

    [Fact]
    public void should_use_only_confirmed_counted_cash_without_counting_returned_deposits_as_income()
    {
        var outcome = OpportunityOutcomes.For(Plan(_sale, _buy), [Sale(), Buy(), Sale(_unlinked) with { SignedCopper = 82_000 }],
            new HashSet<string> { _sale, _buy });

        outcome.RealizedCopper.ShouldEqual("150");
    }

    [Fact]
    public void should_show_a_known_loss_when_sale_fees_exceed_gross_proceeds()
    {
        var position = new PositionCashFlows(new(Guid.NewGuid()), _workspace,
            [new(TradeSide.Buy, 123, "Material", 2, -300, _now), new(TradeSide.Sell, 123, "Material", 2, -50, _now)]);
        var lines = LedgerMath.Lines([], [], [position], null);
        var ids = lines.Select(line => line.Key).ToArray();

        OpportunityOutcomes.For(Plan(ids), lines, ids.ToHashSet()).RealizedCopper.ShouldEqual("-350");
    }

    [Theory]
    [InlineData(LedgerLineStatus.LinkedDuplicate)]
    [InlineData(LedgerLineStatus.InternalTransfer)]
    [InlineData(LedgerLineStatus.Pending)]
    public void should_export_only_links_to_currently_counted_cash(LedgerLineStatus excluded)
    {
        var portableFarmId = Guid.NewGuid();
        var key = CashFlowKeys.Farm(portableFarmId, 0);
        var farmCash = new LedgerLine(key, LedgerOrigin.FarmSession, portableFarmId, _owner, _now,
            CashDirection.Income, LedgerCategory.RawGold, 450, null, Status: excluded);
        var exported = OpportunityLedgerLinkExport.From([Plan(key, _buy)], [farmCash, Buy()]);

        exported.Single().LedgerEntryId.ShouldEqual(_buy);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(LedgerLineStatus.Pending)]
    [InlineData(LedgerLineStatus.LinkedDuplicate)]
    [InlineData(LedgerLineStatus.InternalTransfer)]
    public void should_leave_the_result_unknown_if_a_linked_flow_is_missing_or_no_longer_counted(LedgerLineStatus? status)
    {
        LedgerLine[] lines = status is { } found ? [Buy(), Sale() with { Status = found }] : [Buy()];
        var outcome = OpportunityOutcomes.For(Plan(_sale, _buy), lines, new HashSet<string> { _sale, _buy });

        outcome.RealizedCopper.ShouldBeNull();
        outcome.Linked.Single(row => row.LedgerEntryId == _sale).Copper.ShouldBeNull();
    }

    [Fact]
    public void should_not_assume_a_missing_acquisition_cost_of_zero()
    {
        var outcome = OpportunityOutcomes.For(Plan(_sale), [Sale()], new HashSet<string> { _sale });

        outcome.ProceedsCopper.ShouldEqual("450");
        outcome.RealizedCopper.ShouldBeNull();
    }

    [Theory]
    [InlineData(123, true, 0, true)]
    [InlineData(120, true, 0, false)]
    [InlineData(123, false, 0, false)]
    [InlineData(123, true, 15, false)]
    public void should_only_suggest_an_item_and_character_match_in_the_window(int item, bool owner, int day, bool suggested)
    {
        var line = Sale() with { ItemId = item, CharacterId = owner ? _owner : new(Guid.NewGuid()), At = _now.AddDays(day) };
        var result = OpportunityOutcomes.For(Plan(), [line, Buy()], new HashSet<string> { _buy });

        result.Candidates.Single().Suggested.ShouldEqual(suggested);
        result.Linked.ShouldBeEmpty();
    }

    [Fact]
    public void should_unlink_only_the_requested_flow_without_reopening_the_plan()
    {
        var plan = Plan(_sale, _buy);
        var result = new UnlinkOpportunityLedgerEntry(_workspace, plan.Id, new(_sale)).Handle(new(_workspace, false, [], []), plan);

        result.TryGetResult(out var events).ShouldBeTrue();
        var updated = OpportunityPlans.Reduce((OpportunityPlanLedgerUnlinked)events!.Single().Event, plan)!;
        updated.LedgerEntryIds.Single().ShouldEqual(_buy);
        updated.State.ShouldEqual(OpportunityPlanState.Completed);
    }

    static OpportunityPlans Plan(params string[] links)
    {
        var market = MarketKey.For("eu", "classic", "example");
        var key = $"{MarketItemId.For(market, 123).Value:D}~Research";
        return new(OpportunityPlanId.For(_workspace, key), _workspace, key, new(market, "Research", 123, "generic-v1", _now),
            null, _now, [new(123, 2, _owner)], 0, _now, OpportunityPlanState.Completed, false) { LedgerEntryIds = links };
    }

    static LedgerLine Sale(string? key = null) => new(key ?? _sale, LedgerOrigin.AuctionMail, Guid.NewGuid(), _owner, _now,
        CashDirection.Income, LedgerCategory.AuctionSale, 500, null) { ItemId = 123, ReturnedDepositCopper = 50 };

    static LedgerLine Buy() => new(_buy, LedgerOrigin.MarketTrade, Guid.NewGuid(), _owner, _now,
        CashDirection.Expense, LedgerCategory.Purchase, -300, null) { ItemId = 123 };
}
