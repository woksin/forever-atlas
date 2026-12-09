using ForeverAtlas.Specs.Workspaces.Changes.History.for_RecentChangeWindow.given;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Listing;

namespace ForeverAtlas.Specs.Workspaces.Changes.History.for_RecentChangeWindow;

/// <summary>
/// The legacy journal holds a later change (5) to the wanted item 5 of the character. A contributed change that wrote
/// that item is superseded by it, as a legacy entry would be; one that wrote something else, or names nothing, is not.
/// </summary>
public class when_a_later_change_touches_what_a_contributed_change_wrote : a_workspace_with_streams
{
    RecentChangeRow[] _rows = null!;

    void Because()
    {
        var replaced = new HashSet<RecentChangeKind> { RecentChangeKind.GoalRenamed };
        ContributedChange[] contributed =
        [
            OnWorkspace(2, RecentChangeKind.GoalRenamed, touches: [$"wanted:{character.Value:N}:5"]),
            OnWorkspace(3, RecentChangeKind.GoalRenamed, touches: [$"wanted:{character.Value:N}:9"]),
            OnWorkspace(4, RecentChangeKind.GoalRenamed),
            OnWorkspace(6, RecentChangeKind.GoalRenamed, touches: [$"wanted:{character.Value:N}:5"])
        ];
        _rows = [.. LegacyRecentChangeWindow.Rows(workspace, WorkspaceJournal(5), [], contributed, replaced, contents, Now)];
    }

    UndoAvailability Of(long id) => _rows.Single(row => row.Id == id).Undo;

    [Fact]
    public void should_supersede_the_earlier_change_of_the_same_part() => Of(2).ShouldEqual(UndoAvailability.Superseded);

    [Fact]
    public void should_leave_a_change_of_another_part_available() => Of(3).ShouldEqual(UndoAvailability.Available);

    [Fact]
    public void should_leave_a_change_that_names_no_part_available() => Of(4).ShouldEqual(UndoAvailability.Available);

    [Fact]
    public void should_leave_the_latest_change_of_the_part_available() => Of(6).ShouldEqual(UndoAvailability.Available);
}
