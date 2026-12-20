using ForeverAtlas.Groups.Members;

namespace ForeverAtlas.Specs.Groups.Members.for_GroupMembersStore;

public class when_members_age_past_retention : Specification
{
    static readonly DateTimeOffset Now = new(2026, 6, 1, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void should_prune_unused_members_but_keep_recent_and_referenced_ones_and_show_the_rest_as_forgotten()
    {
        using var members = new PrivateMembersStore();
        var workspace = Guid.NewGuid();
        GroupMemberId Add(string label, int daysAgo)
        {
            var id = new GroupMemberId(Guid.NewGuid());
            members.Store.Add(workspace, id, label, Now.AddDays(-daysAgo));
            return id;
        }

        var stale = Add("Stale", 91);
        var referenced = Add("Referenced", 91);
        var recent = Add("Recent", 89);

        var removed = members.Store.Prune(workspace, Now, new HashSet<Guid> { referenced.Value });

        removed.ShouldEqual(1);
        members.Store.Read(workspace).Select(row => row.Label).Order().ShouldEqual(["Recent", "Referenced"]);
        var labels = members.Store.Labels(workspace, [stale, referenced, recent]);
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

        members.Store.Forget(workspace, id, Now).Removed.ShouldEqual(1);

        members.RawBytes(workspace).ShouldNotContain("UniqueTankLabel");
    }
}
