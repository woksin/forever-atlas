using Cratis.Chronicle.Events;
using ForeverAtlas.Groups.Members;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Groups.Members.for_GroupMembersStore;

public class when_a_member_is_retired : Specification
{
    static readonly DateTimeOffset Now = new(2026, 6, 1, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task should_refuse_the_same_id_again_so_a_redelivered_forget_cannot_delete_a_later_member()
    {
        using var members = new PrivateMembersStore();
        var workspace = WorkspaceId.New();
        var id = new GroupMemberId(Guid.NewGuid());
        members.Store.Add(workspace.Value, id, "First", Now);
        members.Store.Retire(workspace.Value, [id], Now);
        var cleanup = new GroupMembersCleanup(members.Store);
        await cleanup.Forgotten(new GroupMemberForgotten(id, Now), EventContext.EmptyWithEventSourceId(workspace));

        members.Store.Add(workspace.Value, id, "Reused", Now).ShouldBeFalse();
        var other = new GroupMemberId(Guid.NewGuid());
        members.Store.Add(workspace.Value, other, "Other", Now).ShouldBeTrue();
        await cleanup.Forgotten(new GroupMemberForgotten(id, Now), EventContext.EmptyWithEventSourceId(workspace));

        members.Store.Read(workspace.Value).Select(row => row.Label).ShouldEqual(["Other"]);
    }

    [Fact]
    public void should_delete_the_label_after_a_day_even_if_the_cleanup_never_ran()
    {
        using var members = new PrivateMembersStore();
        var workspace = Guid.NewGuid();
        var id = new GroupMemberId(Guid.NewGuid());
        members.Store.Add(workspace, id, "StuckLabel", Now);
        members.Store.Retire(workspace, [id], Now);

        members.Store.ReconcileRetired(workspace, Now.AddHours(23)).ShouldEqual(0);
        members.Store.ReconcileRetired(workspace, Now.AddHours(25)).ShouldEqual(1);

        members.RawBytes(workspace).ShouldNotContain("StuckLabel");
    }
}
