using System.Text.Json;
using ForeverAtlas.Advisor.Mcp.Loopback;

namespace ForeverAtlas.Specs.Advisor.Mcp.Loopback.for_workspace_observations;

public class when_reading_the_workspace_summary : given.two_workspaces
{
    WorkspaceSummaryObservation _summary = null!;

    async Task Because()
    {
        var response = await Call(tools => tools.WorkspaceSummary(default));
        _summary = JsonSerializer.Deserialize<WorkspaceSummaryObservation>(response.Text, JsonSerializerOptions.Web)!;
    }

    [Fact]
    public void should_only_include_goals_in_the_granted_workspace() => _summary.GoldGoals.UntrustedObservations.Single().GoalId.ShouldEqual(_ownGoal);

    [Fact]
    public void should_only_include_characters_in_the_granted_workspace() =>
        _summary.PlayedTime.UntrustedObservations.Single().CharacterId.ShouldEqual(_ownCharacter.Value);
}
