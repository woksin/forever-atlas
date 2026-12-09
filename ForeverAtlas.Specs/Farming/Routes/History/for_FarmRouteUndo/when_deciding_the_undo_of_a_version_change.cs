using ForeverAtlas.Farming;
using ForeverAtlas.Farming.Routes;
using ForeverAtlas.Farming.Routes.History;
using ForeverAtlas.Farming.Routes.ListingAuthored;
using ForeverAtlas.Farming.Routes.SavingAuthored;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes.Undoing;

namespace ForeverAtlas.Specs.Farming.Routes.History.for_FarmRouteUndo;

public class when_deciding_the_undo_of_a_version_change
{
    static readonly WorkspaceId workspace = WorkspaceId.New();
    static readonly Guid route = Guid.NewGuid();
    static readonly Guid earlier = Guid.NewGuid();
    static readonly Guid later = Guid.NewGuid();

    public static TheoryData<string, AuthoredFarmRouteBook?> Refusals => new()
    {
        { "the workspace has no routes", null },
        { "the route is gone", Book(Guid.NewGuid(), later, earlier, later) },
        { "another version is current", Book(route, earlier, earlier, later) },
        { "the earlier version is gone", Book(route, later, later) }
    };

    static AuthoredFarmRouteBook Book(Guid routeId, Guid? current, params Guid[] versions) =>
        new(workspace, [new(routeId, current, [.. versions.Select(version => new FarmRouteVersion(version, null!))])]);

    static FarmRouteVersionEntry Changed(Guid? before, Guid? after) => new(
        4, DateTimeOffset.UnixEpoch, new FarmRouteId(route.ToString("D")),
        before is { } from ? new FarmRouteVersionId(from) : null, after is { } to ? new FarmRouteVersionId(to) : null, null);

    [Fact]
    public void should_make_the_earlier_version_current_again()
    {
        var (compensation, problem) = FarmRouteUndo.Decide(Changed(earlier, later), Book(route, later, earlier, later));

        problem.ShouldBeNull();
        compensation.ShouldEqual(new FarmRouteCurrentVersionRestored(route, earlier));
    }

    [Fact]
    public void should_leave_the_route_without_a_current_version_when_the_change_saved_its_first()
    {
        var (compensation, problem) = FarmRouteUndo.Decide(Changed(null, later), Book(route, later, later));

        problem.ShouldBeNull();
        compensation.ShouldEqual(new FarmRouteCurrentVersionRestored(route, null));
    }

    // The first member names the case in the runner's output.
    [Theory]
    [MemberData(nameof(Refusals))]
    public void should_refuse_when(string reason, AuthoredFarmRouteBook? book)
    {
        var (compensation, problem) = FarmRouteUndo.Decide(Changed(earlier, later), book);

        reason.ShouldNotBeNull();
        compensation.ShouldBeNull();
        problem.ShouldEqual(UndoProblem.StateChanged);
    }
}
