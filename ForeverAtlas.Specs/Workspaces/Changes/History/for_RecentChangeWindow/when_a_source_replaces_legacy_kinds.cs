using ForeverAtlas.Specs.Workspaces.Changes.History.for_RecentChangeWindow.given;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Journal;
using ForeverAtlas.Workspaces.Changes.Listing;

namespace ForeverAtlas.Specs.Workspaces.Changes.History.for_RecentChangeWindow;

public class when_a_source_replaces_legacy_kinds : a_workspace_with_streams
{
    RecentChangeRow[] _rows = null!;
    RecentChangeRow[] _capped = null!;

    void Because()
    {
        var replaced = new HashSet<RecentChangeKind> { RecentChangeKind.LevelingTargetSet };
        var stream = new ChangeStreamId(workspace.Value);
        var contributed = Enumerable.Range(1, 12).Select(id => Contributed(stream, id, named: workspace, legacyKind: RecentChangeKind.LevelingTargetSet)).ToArray();
        _rows = [.. LegacyRecentChangeWindow.Rows(workspace, null, [LegacyJournal(1, 2)], contributed, replaced, contents, Now)];

        // Twelve streams of the workspace's characters, each over the per-stream cap, against the 100-row cap.
        var characters = Enumerable.Range(0, 12).Select(_ => Guid.NewGuid()).ToArray();
        var many = contents with { CharacterIds = characters };
        var flood = characters.SelectMany((id, index) =>
            Enumerable.Range(1, 12).Select(sequence => Contributed(new(id), index * 100 + sequence)));
        _capped = [.. LegacyRecentChangeWindow.Rows(workspace, null, [], flood, replaced, many, Now)];
    }

    [Fact]
    public void should_not_list_the_replaced_legacy_entries_twice() => _rows.Count(row => row.Change is null).ShouldEqual(0);

    [Fact]
    public void should_keep_only_the_newest_ten_of_the_stream_newest_first() => _rows.Select(row => row.Id).ShouldEqual([12L, 11L, 10L, 9L, 8L, 7L, 6L, 5L, 4L, 3L]);

    [Fact]
    public void should_list_at_most_one_hundred_rows() => _capped.Length.ShouldEqual(RecentChangeRow.MaximumRows);

    [Fact]
    public void should_list_the_newest_rows_first() => _capped.Select(row => row.Id).ShouldEqual(_capped.Select(row => row.Id).OrderByDescending(id => id));
}
