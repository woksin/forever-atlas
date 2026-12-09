using System.Text.Json;
using Cratis.Arc;
using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.PlayersMet.Enabling;
using ForeverAtlas.Workspaces.Workspace.Creation;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Specs.Workspaces.PlayersMet.for_EnablePlayersMet;

public class when_the_workspace_is_inactive : Specification
{
    [Theory]
    [InlineData(true, false)]
    [InlineData(false, false)]
    [InlineData(false, true)]
    public async Task should_refuse_to_enable_group_history(bool isDemo, bool retired)
    {
        using var history = new PrivateHistoryStore();
        await using var scenario = new CommandScenario<EnablePlayersMet>();
        history.ConfigureCommands(scenario.Services);
        var workspace = WorkspaceId.New();
        if (isDemo || retired) scenario.Given.ForEventSource(workspace).Events(new WorkspaceCreated(new("Fixture"), isDemo));
        if (retired) scenario.Given.ForEventSource(workspace).Events(new WorkspaceDeleted());
        var command = JsonSerializer.Deserialize<EnablePlayersMet>(
            $$"""{"workspaceId":"{{workspace.Value:D}}"}""", new ArcOptions().JsonSerializerOptions)!;

        var result = await scenario.Execute(command, TestContext.Current.CancellationToken);

        result.ShouldBeAuthorized();
        result.ShouldHaveExceptions();
        // Arc's HTTP exception response mapper converts this failure to 404 and sets the response error code.
        result.ExceptionMessages.ShouldEqual(new[] { "players-met.inactive-workspace" });
        await scenario.ShouldNotHaveAppendedEvents();
    }
}
