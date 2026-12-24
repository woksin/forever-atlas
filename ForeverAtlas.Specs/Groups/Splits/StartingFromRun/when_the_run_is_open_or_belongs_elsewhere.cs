using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Groups.Splits.StartingFromRun;

public class when_the_run_is_open_or_belongs_elsewhere : Specification
{
    public enum Case
    {
        OpenRun,
        AnotherWorkspacesCharacter,
        DemoWorkspace
    }

    [Theory]
    [InlineData(Case.OpenRun)]
    [InlineData(Case.AnotherWorkspacesCharacter)]
    [InlineData(Case.DemoWorkspace)]
    public async Task should_refuse_to_start_a_split(Case refusal)
    {
        var scenario = new RunSplitScenario(RunSplitScenario.Run("run-1", left: refusal != Case.OpenRun));
        var command = scenario.Command("run-1");
        if (refusal == Case.AnotherWorkspacesCharacter)
        {
            var foreign = CharacterId.New();
            scenario.AddCharacter(foreign, WorkspaceId.New(), RunSplitScenario.Run("run-1"));
            command = command with { CharacterId = foreign };
        }

        var (_, _, refused) = await scenario.Start(command, scenario.Workspace with { IsDemo = refusal == Case.DemoWorkspace });

        refused.ShouldBeTrue();
    }
}
