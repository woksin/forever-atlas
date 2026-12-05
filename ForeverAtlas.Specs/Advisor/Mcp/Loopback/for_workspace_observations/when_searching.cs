using ForeverAtlas.Advisor.Tools.WorkspaceReads;

namespace ForeverAtlas.Specs.Advisor.Mcp.Loopback.for_workspace_observations;

public class when_searching : given.two_workspaces
{
    SearchObservation _result = null!;

    async Task Because() => _result = await Call(tools => tools.Search("Tracked grain", default));

    [Fact]
    public void should_only_return_the_granted_workspaces_matching_item() => _result.UntrustedObservations.SelectMany(group => group.Hits).Single().ItemId.ShouldEqual(81501);
}
