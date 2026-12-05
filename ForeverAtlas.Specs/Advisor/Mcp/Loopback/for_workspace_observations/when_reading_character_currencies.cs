using ForeverAtlas.Advisor.Tools.WorkspaceReads;

namespace ForeverAtlas.Specs.Advisor.Mcp.Loopback.for_workspace_observations;

public class when_reading_character_currencies : given.two_workspaces
{
    CurrencyObservation _result = null!;

    async Task Because() => _result = await Call(tools => tools.Currencies(_ownCharacter.Value, default));

    [Fact]
    public void should_return_the_granted_characters_balance() => _result.Balances.UntrustedObservations.Single().Quantity.ShouldEqual(10L);
    [Fact]
    public void should_include_the_balance_observation_time() => _result.Coverage.ObservedAt.ShouldEqual(_observedAt);
}
