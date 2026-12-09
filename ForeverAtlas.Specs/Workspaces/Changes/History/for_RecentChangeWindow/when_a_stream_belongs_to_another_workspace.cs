using ForeverAtlas.Specs.Workspaces.Changes.History.for_RecentChangeWindow.given;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Listing;

namespace ForeverAtlas.Specs.Workspaces.Changes.History.for_RecentChangeWindow;

public class when_a_stream_belongs_to_another_workspace : a_workspace_with_streams
{
    RecentChangeRow[] _rows = null!;
    RecentChangeRow[] _whenDeleted = null!;

    void Because()
    {
        var contributed = new[]
        {
            Contributed(new(Guid.NewGuid()), 1, named: WorkspaceId.New()),
            Contributed(new(Guid.NewGuid()), 2),
            Contributed(new(character.Value), 3),
            Contributed(new(Guid.NewGuid()), 4, named: workspace)
        };
        _rows = [.. RecentChangeWindow.Rows(workspace, contributed, contents, Now)];
        _whenDeleted = [.. RecentChangeWindow.Rows(workspace, contributed, contents with { IsDeleted = true }, Now)];
    }

    [Fact]
    public void should_list_only_the_streams_of_the_workspace() => _rows.Select(row => row.Id).ShouldEqual([4L, 3L]);

    [Fact]
    public void should_list_nothing_when_the_workspace_is_deleted() => _whenDeleted.ShouldBeEmpty();
}
