using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Progression.Raids.Plans;
using ForeverAtlas.Progression.Raids.Readiness;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Progression.Raids.Readiness;

public class when_reading_a_raid_plan_in_a_workspace : Specification
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task should_return_the_plan_only_in_its_workspace(bool ownsPlan)
    {
        var (scope, plan, models) = Scenario(ownsPlan);
        var result = await RaidPlan.RaidPlanById(scope, plan.Id, models);

        (result?.Id).ShouldEqual(ownsPlan ? plan.Id : null);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task should_return_readiness_only_in_the_plans_workspace(bool ownsPlan)
    {
        var (scope, plan, models) = Scenario(ownsPlan);
        var result = await RaidReadiness.ReadinessForPlan(scope, plan.Id, models, TimeProvider.System);

        (result?.RaidPlanId).ShouldEqual(ownsPlan ? plan.Id : null);
    }

    static (WorkspaceId Scope, RaidPlan Plan, IReadModels Models) Scenario(bool ownsPlan)
    {
        var owner = WorkspaceId.New();
        var now = DateTimeOffset.UnixEpoch;
        var plan = new RaidPlan(new(Guid.NewGuid()), owner, "test-raid", "Test raid", now.AddDays(1), null,
            [], false, null, null, now, [], [], "test-build", "test-catalog");
        var models = Substitute.For<IReadModels>();
        models.GetInstanceById<RaidPlan>(plan.Id.Value).Returns(Task.FromResult<RaidPlan?>(plan));
        return (ownsPlan ? owner : WorkspaceId.New(), plan, models);
    }
}
