using ModelContextProtocol;

namespace ForeverAtlas.Specs.Advisor.Mcp.Loopback.for_workspace_observations;

public class when_reading_foreign_character_currencies : given.two_workspaces
{
    Exception? _refusal;

    async Task Because() => _refusal = await Catch.Exception(() => Call(tools => tools.Currencies(_foreignCharacter.Value, default)));

    [Fact]
    public void should_refuse_the_foreign_character_id() => _refusal.ShouldBeOfExactType<McpException>();
}
