using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using ForeverAtlas.Agenda.WeekPlan;
using ForeverAtlas.Agenda.WeekPlan.Placing;
using ForeverAtlas.Today.Sessions.Generate;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Creation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ForeverAtlas.Specs.Agenda.WeekPlan.Placing;

public class when_placing_with_read_protection_capped : Specification
{
    [Theory]
    [InlineData("Off", false)]
    [InlineData("Off", true)]
    [InlineData("Measure", false)]
    [InlineData("Measure", true)]
    public async Task should_refuse_only_the_block_that_needs_a_protected_source_read(string maximumMode, bool linked)
    {
        await using var scenario = new CommandScenario<PlaceWeekBlock>();
        scenario.PinGeneratedValue("id", WeekBlockId.New());
        scenario.Services.AddSingleton<IConfiguration>(new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["ReadProtection:MaximumMode"] = maximumMode }).Build());
        var workspace = WorkspaceId.New();
        var recommendation = new RecommendationId(Guid.NewGuid());
        scenario.Given.ForEventSource(workspace).Events(new WorkspaceCreated(new("Personal"), false));
        if (linked)
        {
            var evaluatedAt = DateTimeOffset.UnixEpoch;
            scenario.Given.ForEventSource(recommendation).Events(new RecommendationGenerated(
                Guid.NewGuid(), workspace, null, "test-activity", "once", "farm", "test",
                null, 30, "high", "test", evaluatedAt, evaluatedAt.AddDays(1)));
        }

        var command = new PlaceWeekBlock(workspace, null, WeekBlockRules.Farm, "Farm", "1970-01-01", 0, 30,
            linked ? WeekBlockRules.TodayPlan : WeekBlockRules.Manual, linked ? recommendation.Value : null);

        var result = await scenario.Execute(command);

        if (linked)
        {
            result.HasExceptions.ShouldBeTrue();
            result.IsRetryable.ShouldBeFalse();
            await scenario.ShouldNotHaveAppendedEvents();
        }
        else
        {
            result.IsSuccess.ShouldBeTrue();
            scenario.AppendedEvents.ShouldContain(entry => entry.Event.Content is WeekBlockPlaced placed &&
                placed.WorkspaceId == workspace && placed.Source == WeekBlockRules.Manual && placed.SourceId is null);
        }
    }
}
