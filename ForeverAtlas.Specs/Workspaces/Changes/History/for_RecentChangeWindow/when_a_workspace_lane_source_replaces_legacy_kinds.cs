using ForeverAtlas.Goals.Tree;
using ForeverAtlas.Specs.Workspaces.Changes.History.for_RecentChangeWindow.given;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Listing;

namespace ForeverAtlas.Specs.Workspaces.Changes.History.for_RecentChangeWindow;

public class when_a_workspace_lane_source_replaces_legacy_kinds : a_workspace_with_streams
{
    readonly AccountGoalId _goal = new(Guid.NewGuid());
    RecentChangeRow[] _rows = null!;

    void Because()
    {
        var replaced = new HashSet<RecentChangeKind> { RecentChangeKind.WantedItemAdded };
        var details = new RecentChangeRowDetails(_goal, "Epic mount", "Mount", 3);
        _rows = [.. LegacyRecentChangeWindow.Rows(
            workspace, WorkspaceJournal(1, 2), [], [OnWorkspace(1, RecentChangeKind.WantedItemAdded, details), OnWorkspace(2, RecentChangeKind.WantedItemAdded)],
            replaced, contents, Now)];
    }

    [Fact]
    public void should_list_each_change_once_from_the_source() => _rows.Select(row => (row.Id, row.Change)).ShouldEqual([(2L, "key"), (1L, "key")]);

    [Fact]
    public void should_keep_the_legacy_kind_on_the_wire() => _rows.All(row => row.Kind == RecentChangeKind.WantedItemAdded).ShouldBeTrue();

    [Fact]
    public void should_name_no_stream_as_a_legacy_workspace_row_names_none() => _rows.All(row => row.StreamId is null).ShouldBeTrue();

    [Fact]
    public void should_carry_the_extra_members_of_the_row() =>
        (_rows[1].GoalId, _rows[1].GoalName, _rows[1].PriorGoalName, _rows[1].GoalCount).ShouldEqual((_goal, "Epic mount", "Mount", 3));

    [Fact]
    public void should_count_one_goal_when_the_source_gives_no_details() => _rows[0].GoalCount.ShouldEqual(1);
}
