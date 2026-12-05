using ForeverAtlas.Advisor.Tools.WorkspaceReads;

namespace ForeverAtlas.Specs.Advisor.Mcp.Loopback.for_workspace_observations;

public class when_reading_world_buffs : given.two_workspaces
{
    ObservationPage<WorldBuffObservation> _result = null!;

    async Task Because() => _result = await Call(tools => tools.WorldBuffs(default));

    [Fact]
    public void should_return_only_granted_character_snapshots() => _result.UntrustedObservations.Single().CharacterId.ShouldEqual(_ownCharacter.Value);
}
