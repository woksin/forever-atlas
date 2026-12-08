using ForeverAtlas.Specs.Workspaces.Changes.History.for_RecentChangeWindow.given;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Listing;

namespace ForeverAtlas.Specs.Workspaces.Changes.History.for_RecentChangeWindow;

/// <summary>
/// Thirty legacy workspace changes no source replaces (1 through 30) and thirty contributed in the workspace lane
/// (31 through 60): the workspace journal keeps its newest fifty across both, not ten per stream.
/// </summary>
public class when_legacy_and_contributed_workspace_changes_exceed_the_cap : a_workspace_with_streams
{
    RecentChangeRow[] _rows = null!;

    void Because()
    {
        var replaced = new HashSet<RecentChangeKind> { RecentChangeKind.GoalRenamed };
        var legacy = WorkspaceJournal([.. Enumerable.Range(1, 30).Select(id => (ulong)id)]);
        var contributed = Enumerable.Range(31, 30).Select(id => OnWorkspace(id, RecentChangeKind.GoalRenamed));
        _rows = [.. LegacyRecentChangeWindow.Rows(workspace, legacy, [], contributed, replaced, contents, Now)];
    }

    [Fact]
    public void should_keep_the_newest_fifty_across_both_newest_first() =>
        _rows.Select(row => row.Id).ShouldEqual(Enumerable.Range(11, 50).Reverse().Select(id => (long)id));

    [Fact]
    public void should_keep_every_contributed_change() => _rows.Count(row => row.Change is not null).ShouldEqual(30);
}
