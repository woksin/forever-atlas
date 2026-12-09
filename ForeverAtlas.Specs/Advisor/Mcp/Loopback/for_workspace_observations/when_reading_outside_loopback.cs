using ForeverAtlas.Advisor.Tools.WorkspaceReads;
using Microsoft.AspNetCore.Http;

namespace ForeverAtlas.Specs.Advisor.Mcp.Loopback.for_workspace_observations;

public class when_reading_outside_loopback : given.two_workspaces
{
    (int Status, QuietHoursObservation Result) _response;

    async Task Because() => _response = await ThroughBoundary(tools => tools.QuietHours(default), directLoopback: false);

    [Fact]
    public void should_refuse_even_a_valid_grant() => _response.Status.ShouldEqual(StatusCodes.Status403Forbidden);
    [Fact]
    public void should_not_deliver_any_workspace_data() => _response.Result.ShouldBeNull();
}
