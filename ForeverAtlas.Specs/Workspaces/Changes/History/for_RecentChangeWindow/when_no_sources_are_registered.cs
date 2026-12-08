using ForeverAtlas.Specs.Workspaces.Changes.History.for_RecentChangeWindow.given;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Journal;
using ForeverAtlas.Workspaces.Changes.Listing;

namespace ForeverAtlas.Specs.Workspaces.Changes.History.for_RecentChangeWindow;

public class when_no_sources_are_registered : a_workspace_with_streams
{
    RecentChangeRow[] _rows = null!;

    void Because() => _rows = [.. LegacyRecentChangeWindow.Rows(
        workspace, null, [LegacyJournal(7, 8, 9)], [], LegacyRecentChangeWindow.ReplacedBy(null), contents, Now)];

    [Fact]
    public void should_list_every_legacy_entry_newest_first() => _rows.Select(row => row.Id).ShouldEqual([9L, 8L, 7L]);

    [Fact]
    public void should_keep_the_legacy_kind() => _rows.All(row => row.Kind == RecentChangeKind.LevelingTargetSet).ShouldBeTrue();

    [Fact]
    public void should_not_carry_a_change_key() => _rows.All(row => row.Change is null).ShouldBeTrue();
}
