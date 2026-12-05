using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Agenda.WeekPlan;
using ForeverAtlas.Agenda.WeekPlan.Placing;
using ForeverAtlas.Today.Sessions.Generate;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Specs.Agenda.WeekPlan.Placing;

public class when_placing_a_saved_recommendation : Specification
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task should_place_the_block_only_in_the_recommendations_workspace(bool ownsSource)
    {
        var scope = new WorkspaceContents(WorkspaceId.New(), false, [], []);
        var now = DateTimeOffset.UnixEpoch;
        var recommendation = new SavedRecommendation(new(Guid.NewGuid()), Guid.NewGuid(), ownsSource ? scope.Id : WorkspaceId.New(),
            null, "test-activity", "once", "farm", "test", null, 30, "high", "test", now, now.AddDays(1));
        var reads = Substitute.For<IDecisionReads>();
        reads.Get<SavedRecommendation>(recommendation.Id.Value).Returns(DecisionRead<SavedRecommendation>.Unprotected(recommendation.Id.Value, recommendation));
        var command = new PlaceWeekBlock(scope.Id, null, WeekBlockRules.Farm, "Farm", "1970-01-01", 0, 30, WeekBlockRules.TodayPlan, recommendation.Id.Value);

        var result = await command.Provide(scope, reads);

        result.TryGetResult(out _).ShouldEqual(ownsSource);
    }
}
