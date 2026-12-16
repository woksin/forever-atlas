using ForeverAtlas.Recap.Screenshots.Indexing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Specs.Recap.Screenshots.Indexing.for_ScreenshotListing;

public class when_replaying_workspace_readings : Specification
{
    [Fact]
    public void should_replace_the_previous_listing_and_clear_it_on_workspace_deletion()
    {
        var workspace = WorkspaceId.New();
        var context = EventContext.EmptyWithEventSourceId(workspace);
        var first = new ScreenshotListingReport([new("first.png", DateTimeOffset.UnixEpoch)], 0);
        var second = new ScreenshotListingReport([], 2);
        var previous = ScreenshotListing.Reduce(new ScreenshotListingReported(first), null, context);

        var replaced = ScreenshotListing.Reduce(new ScreenshotListingReported(second), previous, context);

        replaced.Id.ShouldEqual(workspace);
        replaced.Report.ShouldEqual(second);
        ScreenshotListing.Reduce(new WorkspaceDeleted(), replaced).ShouldBeNull();
    }
}
