using NSubstitute.ExceptionExtensions;
using Cratis.Chronicle.EventSequences;
using Cratis.Chronicle.Testing.EventSequences;
using ForeverAtlas.Groups.Members;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Groups.Members.for_GroupMembersStore;

public class when_a_fact_cannot_be_recorded : Specification
{
    static readonly DateTimeOffset Now = new(2026, 6, 1, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task should_keep_a_label_free_pending_fact_and_record_it_once_on_the_next_attempt()
    {
        using var members = new PrivateMembersStore();
        using var scenario = new EventScenario();
        var workspace = WorkspaceId.New();
        var forgotten = new GroupMemberId(Guid.NewGuid());
        members.Store.Add(workspace.Value, forgotten, "PendingLabel", Now);
        members.Store.Add(workspace.Value, new GroupMemberId(Guid.NewGuid()), "OldLabel", Now.AddDays(-100));

        members.Store.Forget(workspace.Value, forgotten, Now).Removed.ShouldEqual(1);
        members.Store.Prune(workspace.Value, Now, new HashSet<Guid>()).ShouldEqual(1);
        var failing = Substitute.For<IEventLog>();
        failing.AppendMany(default!).ThrowsForAnyArgs(new IOException());

        (await GroupMembersWorkspaces.Deliver(members.Store, failing, workspace.Value)).ShouldBeFalse();

        members.Store.Pending(workspace.Value).Length.ShouldEqual(2);
        members.RawBytes(workspace.Value).ShouldNotContain("PendingLabel");
        members.RawBytes(workspace.Value).ShouldNotContain("OldLabel");

        (await GroupMembersWorkspaces.Deliver(members.Store, scenario.EventLog, workspace.Value)).ShouldBeTrue();
        (await GroupMembersWorkspaces.Deliver(members.Store, scenario.EventLog, workspace.Value)).ShouldBeTrue();

        members.Store.Pending(workspace.Value).ShouldBeEmpty();
        await scenario.EventLog.ShouldHaveTailSequenceNumber(1);
    }
}
