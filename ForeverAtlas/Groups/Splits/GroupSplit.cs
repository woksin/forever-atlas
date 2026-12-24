using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Farming;
using ForeverAtlas.Groups.Members;
using ForeverAtlas.Groups.Splits.Closing;
using ForeverAtlas.Groups.Splits.Costs;
using ForeverAtlas.Groups.Splits.Linking;
using ForeverAtlas.Groups.Splits.Payouts;
using ForeverAtlas.Groups.Splits.Pot;
using ForeverAtlas.Groups.Splits.Rules;
using ForeverAtlas.Groups.Splits.Seats;
using ForeverAtlas.Groups.Splits.Starting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Groups.Splits;

public record GroupSplitId(Guid Value) : EventSourceId<Guid>(Value), IGeneratable<GroupSplitId>
{
    public static GroupSplitId New() => new(Guid.NewGuid());

    /// <summary>One split per run: the character is left out so linking characters later keeps the ID.</summary>
    internal static GroupSplitId ForRun(WorkspaceId workspace, string runId) => new(ObservationIdentifier.For("group-split-run", workspace, runId));
}

public record SplitSeat(int Number, GroupMemberId? MemberId = null, int Minutes = 0);

[ReadModel]
public record GroupSplit(GroupSplitId Id, WorkspaceId WorkspaceId, CharacterId CharacterId, string Instance, string Date,
    int SeatCount, FarmSessionId? FarmSessionId, SplitRule Rule, SplitSeat[] Seats, SplitItem[] Items, SplitSale[] Sales,
    SplitCost[] Costs, SplitSentPayout[] Sent, DateTimeOffset? ClosedAt = null)
{
    public static GroupSplit Reduce(GroupSplitStarted started, GroupSplit? current, EventContext context) =>
        current ?? new(new(Guid.Parse(context.EventSourceId.Value)), started.WorkspaceId, started.CharacterId, started.Instance, started.Date,
            started.SeatCount, null, SplitRule.Default, [.. Enumerable.Range(1, started.SeatCount).Select(number => new SplitSeat(number))], [], [], [], []);

    public static GroupSplit? Reduce(GroupSplitRemovedWithWorkspace removed, GroupSplit? current) => null;

    public static GroupSplit? Reduce(GroupSplitFarmSessionLinked linked, GroupSplit? current) =>
        current is null ? null : current with { FarmSessionId = linked.FarmSessionId };

    public static GroupSplit? Reduce(GroupSplitSeatCleared cleared, GroupSplit? current) =>
        current?.WithSeat(cleared.Seat, seat => seat with { MemberId = null });

    public static GroupSplit? Reduce(GroupSplitSeatAssigned assigned, GroupSplit? current) =>
        current?.WithSeat(assigned.Seat, seat => seat with { MemberId = assigned.MemberId });

    public static GroupSplit? Reduce(GroupSplitSeatTimeRecorded recorded, GroupSplit? current) =>
        current?.WithSeat(recorded.Seat, seat => seat with { Minutes = recorded.Minutes });

    public static GroupSplit? Reduce(GroupSplitPotItemAdded added, GroupSplit? current) =>
        current is null ? null : current with { Items = [.. current.Items.Where(item => item.ItemId != added.Item.ItemId), added.Item] };

    public static GroupSplit? Reduce(GroupSplitPotItemRemoved removed, GroupSplit? current) =>
        current is null ? null : current with { Items = [.. current.Items.Where(item => item.ItemId != removed.ItemId)] };

    public static GroupSplit? Reduce(GroupSplitSaleLinked linked, GroupSplit? current) =>
        current is null ? null : current with { Sales = [.. current.Sales.Where(sale => sale.Key != linked.Sale.Key), linked.Sale] };

    public static GroupSplit? Reduce(GroupSplitSaleUnlinked unlinked, GroupSplit? current) =>
        current is null ? null : current with { Sales = [.. current.Sales.Where(sale => sale.Key != unlinked.Key)] };

    public static GroupSplit? Reduce(GroupSplitCostRecorded recorded, GroupSplit? current) =>
        current is null ? null : current with { Costs = [.. current.Costs.Where(cost => cost.Id != recorded.Cost.Id), recorded.Cost] };

    public static GroupSplit? Reduce(GroupSplitCostRemoved removed, GroupSplit? current) =>
        current is null ? null : current with { Costs = [.. current.Costs.Where(cost => cost.Id != removed.Id)] };

    public static GroupSplit? Reduce(GroupSplitRuleSet set, GroupSplit? current) => current is null ? null : current with { Rule = set.Rule };

    public static GroupSplit? Reduce(GroupSplitClosed closed, GroupSplit? current) =>
        current is null ? null : current with { ClosedAt = current.ClosedAt ?? closed.At };

    public static GroupSplit? Reduce(GroupSplitReopened reopened, GroupSplit? current) => current is null ? null : current with { ClosedAt = null };

    public static GroupSplit? Reduce(GroupSplitPayoutMarkedSent marked, GroupSplit? current) =>
        current is null ? null : current with { Sent = [.. current.Sent.Where(sent => sent.Seat != marked.Seat), new SplitSentPayout(marked.Seat, marked.SentAt)] };

    public static GroupSplit? Reduce(GroupSplitPayoutUnmarked unmarked, GroupSplit? current) =>
        current is null ? null : current with { Sent = [.. current.Sent.Where(sent => sent.Seat != unmarked.Seat)] };

    internal IEnumerable<GroupMemberId> MemberIds => Seats.Select(seat => seat.MemberId).OfType<GroupMemberId>();

    GroupSplit WithSeat(int number, Func<SplitSeat, SplitSeat> change) =>
        this with { Seats = [.. Seats.Select(seat => seat.Number == number ? change(seat) : seat)] };
}
