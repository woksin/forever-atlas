using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Testing.Commands;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Groups.Splits;
using ForeverAtlas.Groups.Splits.Starting;
using ForeverAtlas.Groups.Splits.StartingFromRun;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Creation;

namespace ForeverAtlas.Specs.Groups.Splits.StartingFromRun;

public class when_repeating_the_same_run : Specification
{
    [Fact]
    public async Task should_answer_with_the_existing_split_and_append_nothing()
    {
        await using var pipeline = new CommandScenario<StartGroupSplitFromRun>();
        var scenario = new RunSplitScenario();
        var id = GroupSplitId.ForRun(scenario.WorkspaceId, "run-1");
        pipeline.Given.ForEventSource(scenario.WorkspaceId).Events(
            new WorkspaceCreated(new("Fixture"), false),
            new WorkspaceImportIndexed(new(Guid.NewGuid()), [scenario.CharacterId.Value]),
            new WorkspaceGroupSplitIndexed(id.Value));

        var result = await pipeline.Execute(scenario.Command("run-1", 10), TestContext.Current.CancellationToken);

        result.ShouldBeSuccessful();
        var response = ((CommandResult<StartedRunSplit>)result).Response!;
        response.SplitId.ShouldEqual(id);
        response.AlreadyStarted.ShouldBeTrue();
        response.MissingItemIds.ShouldContainOnly(10);
        await pipeline.ShouldNotHaveAppendedEvents();
    }

    [Fact]
    public async Task should_refuse_a_start_that_loses_a_race_for_the_same_run()
    {
        await using var pipeline = new CommandScenario<StartGroupSplitFromRun>();
        var scenario = new RunSplitScenario(RunSplitScenario.Run("run-1"));
        pipeline.Given.ForEventSource(scenario.WorkspaceId).Events(
            new WorkspaceCreated(new("Fixture"), false),
            new WorkspaceImportIndexed(new(Guid.NewGuid()), [scenario.CharacterId.Value]));
        pipeline.Given.ForEventSource(scenario.CharacterId).ReadModel(
            (await scenario.Models.GetInstanceById<CharacterDetail>(scenario.CharacterId.Value))!);
        pipeline.AppendConcurrently(scenario.WorkspaceId,
            new WorkspaceGroupSplitIndexed(GroupSplitId.ForRun(scenario.WorkspaceId, "run-1").Value));

        var result = await pipeline.Execute(scenario.Command("run-1"), TestContext.Current.CancellationToken);

        result.ValidationResults.ShouldContain(rule => rule.Reason == ValidationResultReason.ConcurrencyViolation);
        await pipeline.ShouldNotHaveAppendedEvents();
    }
}
