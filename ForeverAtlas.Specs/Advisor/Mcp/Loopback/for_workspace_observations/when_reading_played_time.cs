using ForeverAtlas.Advisor.Tools.WorkspaceReads;

namespace ForeverAtlas.Specs.Advisor.Mcp.Loopback.for_workspace_observations;

public class when_reading_played_time : given.two_workspaces
{
    ObservationPage<PlayedTimeObservation> _result = null!;

    async Task Because() => _result = await Call(tools => tools.PlayedTime(default));

    [Fact]
    public void should_return_only_granted_characters() => _result.UntrustedObservations.Single().CharacterId.ShouldEqual(_ownCharacter.Value);
}
