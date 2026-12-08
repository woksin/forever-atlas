using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Listing;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Specs.Workspaces.Changes.History.for_RecentChangeWindow;

public class when_both_lanes_contribute_more_than_the_window_keeps : Specification
{
    static readonly DateTimeOffset Now = DateTimeOffset.UnixEpoch;
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly Guid[] _streams = [.. Enumerable.Range(0, 6).Select(_ => Guid.NewGuid())];
    ContributedChange[] _contributions = null!;
    RecentChangeRow[] _rows = null!;

    void Establish() => _contributions =
    [
        .. Enumerable.Range(1001, 60).Select(id => Change(_workspace.Value, id, RecentChangeLane.Workspace)),
        .. _streams.SelectMany((stream, index) => Enumerable.Range(index * 300 + 1, 12)
            .Select(id => Change(stream, id, RecentChangeLane.Stream)))
    ];

    void Because() => _rows = [.. RecentChangeWindow.Rows(_workspace, _contributions, new WorkspaceContents(_workspace, false, _streams, []), Now)];

    [Fact]
    public void should_list_the_newest_hundred_rows_after_capping_each_lane() => _rows.Select(row => (row.Id, row.StreamId)).ShouldEqual(
    [
        .. StreamRows(5),
        .. StreamRows(4),
        .. Enumerable.Range(1011, 50).Reverse().Select(id => ((long)id, (Guid?)null)),
        .. StreamRows(3),
        .. StreamRows(2),
        .. StreamRows(1)
    ]);

    [Fact]
    public void should_list_only_rows_with_their_contributed_keys() => _rows.All(row => row.Change == "specs.change").ShouldBeTrue();

    static ContributedChange Change(Guid stream, long id, RecentChangeLane lane) =>
        new(new(stream), id, Now, "specs.change", null, null, null, false, null, _ => UndoAvailability.Available, Lane: lane);

    IEnumerable<(long, Guid?)> StreamRows(int index) =>
        Enumerable.Range(index * 300 + 3, 10).Reverse().Select(id => ((long)id, (Guid?)_streams[index]));
}
