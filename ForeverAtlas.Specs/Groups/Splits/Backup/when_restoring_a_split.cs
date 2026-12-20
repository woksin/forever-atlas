using System.Text.Json;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Groups.Members;
using ForeverAtlas.Groups.Splits.Closing;
using ForeverAtlas.Groups.Splits.Payouts;
using ForeverAtlas.Groups.Splits.Seats;
using ForeverAtlas.Groups.Splits.Starting;
using ForeverAtlas.Ledger.GroupSplits;
using ForeverAtlas.Ledger.GroupSplits.Backup;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Specs.Groups.Splits.Backup;

public class when_restoring_a_split : Specification
{
    [Theory]
    [InlineData(2, true)]
    [InlineData(1, false)]
    public void should_restore_the_paid_expense_and_closed_status_without_member_assignments(int paidSeat, bool valid)
    {
        var split = SplitScenario.Create() with { Sent = [new SplitSentPayout(paidSeat, SplitScenario.Time)], ClosedAt = SplitScenario.Time.AddMinutes(1) };
        split.Seats[1] = split.Seats[1] with { MemberId = new GroupMemberId(Guid.NewGuid()) };
        var destination = WorkspaceId.New();
        var banker = CharacterId.New();
        var context = BackupRestoreContext.FromResolver(destination, id => id == split.CharacterId.Value ? banker : null);
        var plan = new GroupSplitsSection(null!).Restore(JsonSerializer.SerializeToElement(new[] { SplitExport.From(split) }), context);
        (plan.Refusal is null).ShouldEqual(valid);
        if (!valid) { plan.Events.ShouldBeEmpty(); return; }
        var facts = plan.Events.Select(pair => pair.Event).ToArray();
        facts.OfType<GroupSplitSeatAssigned>().ShouldBeEmpty();
        facts.OfType<GroupSplitStarted>().Single().CharacterId.ShouldEqual(banker);
        facts.OfType<GroupSplitPayoutRecordedInLedger>().Single().Amount.Value.ShouldEqual(33_334);
        facts.OfType<GroupSplitClosed>().Single().At.ShouldEqual(split.ClosedAt!.Value);
    }
}
