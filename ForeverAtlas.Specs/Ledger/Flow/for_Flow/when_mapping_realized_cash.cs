using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Ledger;
using ForeverAtlas.Ledger.Flow;
using ForeverAtlas.Ledger.OwnTransfers;
using ForeverAtlas.Ledger.Statement;
using ForeverAtlas.Workspaces;
using FlowView = ForeverAtlas.Ledger.Flow.Flow;

namespace ForeverAtlas.Specs.Ledger.Flow.for_Flow;

public class when_mapping_realized_cash : Specification
{
    static readonly DateTimeOffset _at = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void should_count_only_one_movement_for_both_sides_of_a_transfer()
    {
        WorkspaceId workspace = Guid.NewGuid();
        var sender = CharacterId.New();
        var recipient = CharacterId.New();
        var transfer = new OwnMailTransfer(new(Guid.NewGuid()), workspace, sender, recipient,
            new("fa-sent-1234abcd", _at.AddDays(-1), _at, 2500, []));
        var lines = LedgerMath.Lines([], [], [], null, ownTransfers: [transfer])
            .Append(Line("sale", CashDirection.Income, 3000, sender));

        var edges = FlowView.Edges(lines);

        edges.Select(edge => (edge.From.Kind, edge.From.CharacterId, edge.To.CharacterId, edge.Copper, edge.LineCount)).ShouldEqual(
            [(LedgerFlowNodeKind.Income, null, sender, 3000L, 1), (LedgerFlowNodeKind.Character, sender, recipient, 2500L, 2)]);
    }

    [Theory]
    [InlineData(CashDirection.Income)]
    [InlineData(CashDirection.Expense)]
    public void should_leave_unattributed_cash_at_the_account_node(CashDirection direction)
    {
        var edge = FlowView.Edges([Line("cash", direction, 125)]).Single();

        var unknown = direction == CashDirection.Income ? edge.To : edge.From;
        unknown.Kind.ShouldEqual(LedgerFlowNodeKind.Unknown);
    }

    [Theory]
    [InlineData(LedgerLineStatus.LinkedDuplicate, "original", false)]
    [InlineData(LedgerLineStatus.Pending, null, false)]
    [InlineData(LedgerLineStatus.InternalTransfer, null, false)]
    [InlineData(LedgerLineStatus.Counted, null, true)]
    public void should_omit_rows_that_do_not_represent_realized_or_paired_cash(LedgerLineStatus status, string? linkedKey, bool sample)
    {
        var counted = Line("original", CashDirection.Income, 125);
        var omitted = Line("omitted", CashDirection.Income, 500) with { Status = status, LinkedKey = linkedKey, IsSample = sample };

        var edge = FlowView.Edges([counted, omitted]).Single();

        (edge.Copper, edge.LineCount).ShouldEqual((125L, 1));
    }

    [Fact]
    public void should_show_no_edges_for_an_empty_browser_local_period()
    {
        var zone = TimeZoneInfo.CreateCustomTimeZone("UTC-2", TimeSpan.FromHours(-2), "UTC-2", "UTC-2");
        var localDay = new DateOnly(2026, 1, 1);
        var beforeLocalMidnight = Line("cash", CashDirection.Income, 125) with { At = _at.AddHours(-11) };

        FlowView.Edges(FlowView.InPeriod([beforeLocalMidnight], localDay, localDay.AddDays(1), zone, _at)).ShouldBeEmpty();
    }

    [Fact]
    public void should_match_a_grouped_band_to_only_its_contributing_statement_rows()
    {
        var lines = new[]
        {
            Line("main", CashDirection.Income, 9500, CharacterId.New()),
            Line("small-a", CashDirection.Income, 250, CharacterId.New()),
            Line("small-b", CashDirection.Income, 250, CharacterId.New())
        };
        var other = FlowView.Edges(lines).Single(edge => edge.To.Kind == LedgerFlowNodeKind.Other);

        FlowView.LinesForEdge(lines, other.Key).Select(line => line.Key).ShouldEqual(["small-a", "small-b"]);
    }

    static LedgerLine Line(string key, CashDirection direction, long copper, CharacterId? character = null) =>
        new(key, LedgerOrigin.ManualEntry, Guid.NewGuid(), character, _at, direction, LedgerCategory.Other,
            direction == CashDirection.Income ? copper : -copper, null);
}
