using Cratis.Arc.Chronicle.Testing.Queries;
using Cratis.Arc.Queries;
using Cratis.Arc.Testing.Queries;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Journey;
using ForeverAtlas.Characters.Journey.Timeline;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Goals.Tree;
using ForeverAtlas.Goals.Tree.Pace;
using ForeverAtlas.Workspaces;
using Microsoft.Extensions.DependencyInjection;

namespace ForeverAtlas.Specs.Goals.Tree.for_GoalPace;

public class when_reading_pace_in_a_workspace
{
    [Fact]
    async Task should_not_use_another_workspaces_goal_or_character_history()
    {
        await using var scenario = new QueryScenario<GoalPace>();
        scenario.Services.AddSingleton(TimeProvider.System);
        scenario.Services.AddHttpContextAccessor();
        var workspace = WorkspaceId.New();
        var otherWorkspace = WorkspaceId.New();
        var otherOwner = CharacterId.New();
        var now = DateTimeOffset.UtcNow;
        var target = new GoalTarget(GoalMeasure.Level, Amount: 40);
        var staleReference = new AccountGoal(Guid.NewGuid(), "Local goal", target, [otherOwner], now.AddDays(10), null, [], now, null);
        var otherGoal = staleReference with { Id = new(Guid.NewGuid()) };
        scenario.Given.ForEventSource(workspace).ReadModel(new GoalTree(workspace, [staleReference], false));
        scenario.Given.ForEventSource(otherWorkspace).ReadModel(new GoalTree(otherWorkspace, [otherGoal], false));
        scenario.Given.ForEventSource(otherOwner).ReadModel(new CharacterDirectoryEntry(otherOwner, otherWorkspace, "Other character",
            null, null, 37, null, GameRegion.Unknown, GameRuleset.Unknown, now, false));
        scenario.Given.ForEventSource(otherOwner).ReadModel(new CharacterJourney(otherOwner, null,
        [
            new("35", JourneyMomentKind.LevelReached, now.AddDays(-4), null, 35, null),
            new("36", JourneyMomentKind.LevelReached, now.AddDays(-2), null, 36, null),
            new("37", JourneyMomentKind.LevelReached, now, null, 37, null)
        ]));

        var result = await scenario.Perform(nameof(GoalPace.GoalPaceInWorkspace),
            new QueryArguments { ["workspaceId"] = workspace.Value }, cancellationToken: TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess, string.Join(Environment.NewLine, result.ExceptionMessages));
        var pace = ((IEnumerable<GoalPace>)result.Data!).Single();
        (pace.GoalId, pace.State, pace.Reason).ShouldEqual((staleReference.Id, GoalPaceState.Unknown, GoalPaceReason.MissingObservation));
    }
}
