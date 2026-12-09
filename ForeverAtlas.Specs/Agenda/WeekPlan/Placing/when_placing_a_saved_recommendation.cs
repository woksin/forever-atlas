using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using ForeverAtlas.Agenda.WeekPlan;
using ForeverAtlas.Agenda.WeekPlan.Placing;
using ForeverAtlas.Today.Sessions.Generate;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Creation;

namespace ForeverAtlas.Specs.Agenda.WeekPlan.Placing;

public class when_placing_a_saved_recommendation : Specification
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task should_place_the_block_only_in_the_recommendations_workspace(bool ownsSource)
    {
        await using var scenario = new CommandScenario<PlaceWeekBlock>();
        scenario.PinGeneratedValue("id", WeekBlockId.New());
        var workspace = WorkspaceId.New();
        var recommendation = new RecommendationId(Guid.NewGuid());
        var evaluatedAt = DateTimeOffset.UnixEpoch;
        scenario.Given.ForEventSource(workspace).Events(new WorkspaceCreated(new("Personal"), false));
        scenario.Given.ForEventSource(recommendation).Events(new RecommendationGenerated(
            Guid.NewGuid(), ownsSource ? workspace : WorkspaceId.New(), null, "test-activity", "once", "farm", "test",
            null, 30, "high", "test", evaluatedAt, evaluatedAt.AddDays(1)));
        var command = new PlaceWeekBlock(workspace, null, WeekBlockRules.Farm, "Farm", "1970-01-01", 0, 30, WeekBlockRules.TodayPlan, recommendation.Value);

        var result = await scenario.Execute(command);

        if (ownsSource)
        {
            result.IsSuccess.ShouldBeTrue();
            scenario.AppendedEvents.Any(entry => entry.Event.Content is WeekBlockPlaced placed && placed.SourceId == recommendation.Value).ShouldBeTrue();
        }
        else
        {
            result.ValidationResults.ShouldContain(error => error.Members.Contains(nameof(command.SourceId), StringComparer.OrdinalIgnoreCase));
            await scenario.ShouldNotHaveAppendedEvents();
        }
    }
}
