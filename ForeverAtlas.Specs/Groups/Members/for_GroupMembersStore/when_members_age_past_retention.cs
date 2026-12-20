using Cratis.Chronicle.Events;
using ForeverAtlas.Groups.Members;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Groups.Members.for_GroupMembersStore;

public class when_members_age_past_retention : Specification
{
    static readonly DateTimeOffset Now = new(2026, 6, 1, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task should_list_unused_members_and_delete_them_only_when_the_pruned_fact_is_handled()
    {
        using var members = new PrivateMembersStore();
        var workspace = WorkspaceId.New();
        GroupMemberId Add(string label, int daysAgo)
        {
            var id = new GroupMemberId(Guid.NewGuid());
            members.Store.Add(workspace.Value, id, label, Now.AddDays(-daysAgo));
            return id;
        }

        var stale = Add("Stale", 91);
        var referenced = Add("Referenced", 91);
        var recent = Add("Recent", 89);

        var expired = members.Store.Expired(workspace.Value, Now, new HashSet<Guid> { referenced.Value });

        expired.ShouldEqual([stale]);
        members.Store.Read(workspace.Value).Length.ShouldEqual(3);

        var cleanup = new GroupMembersCleanup(members.Store);
        var fact = new GroupMembersPruned(Now, expired);
        await cleanup.Pruned(fact, EventContext.EmptyWithEventSourceId(workspace));
        await cleanup.Pruned(fact, EventContext.EmptyWithEventSourceId(workspace));

        members.Store.Read(workspace.Value).Select(row => row.Label).Order().ShouldEqual(["Recent", "Referenced"]);
        var labels = members.Store.Labels(workspace.Value, [stale, referenced, recent]);
        labels[stale].ShouldEqual(GroupMembersStore.ForgottenLabel);
        labels[referenced].ShouldEqual("Referenced");
    }

    [Fact]
    public void should_not_leave_a_forgotten_label_in_the_private_file()
    {
        using var members = new PrivateMembersStore();
        var workspace = Guid.NewGuid();
        var id = new GroupMemberId(Guid.NewGuid());
        members.Store.Add(workspace, id, "UniqueTankLabel", Now);
        members.RawBytes(workspace).ShouldContain("UniqueTankLabel");

        members.Store.Forget(workspace, [id]).ShouldEqual(1);

        members.RawBytes(workspace).ShouldNotContain("UniqueTankLabel");
    }
}
