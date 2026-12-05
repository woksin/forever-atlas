using ForeverAtlas.Advisor.Tools.WorkspaceReads;

namespace ForeverAtlas.Specs.Advisor.Mcp.Loopback.for_workspace_observations;

public class when_reading_quiet_hours : given.two_workspaces
{
    QuietHoursObservation _result = null!;

    async Task Because() => _result = await Call(tools => tools.QuietHours(default));

    [Fact]
    public void should_report_the_granted_workspaces_policy() => _result.StartMinute.ShouldEqual(90);
    [Fact]
    public void should_not_invent_the_browsers_local_time() => _result.IsQuietNow.ShouldBeNull();
}
