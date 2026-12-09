using ForeverAtlas.Market;
using ForeverAtlas.Market.Opportunities.Plans;
using ForeverAtlas.Market.Opportunities.Plans.Abandoning;
using ForeverAtlas.Market.Opportunities.Plans.Completing;
using ForeverAtlas.Market.Opportunities.Plans.Expiring;
using ForeverAtlas.Market.Providers.Auctionator;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Exporting;

namespace ForeverAtlas.Specs.Market.Opportunities.Plans;

public class when_managing_a_saved_plan : Specification
{
    static readonly DateTimeOffset _adoptedAt = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
    readonly WorkspaceContents _workspace = new(new(Guid.NewGuid()), false, [], []);

    [Theory]
    [InlineData(OpportunityPlanState.Completed)]
    [InlineData(OpportunityPlanState.Abandoned)]
    public void should_only_allow_idempotent_retries_after_closure(OpportunityPlanState state)
    {
        var plan = Plan() with { State = state };
        var completion = new CompleteOpportunityPlan(_workspace.Id, plan.Id).Handle(_workspace, plan);
        var abandonment = new AbandonOpportunityPlan(_workspace.Id, plan.Id).Handle(_workspace, plan);

        completion.TryGetResult(out var completedEvents).ShouldEqual(state == OpportunityPlanState.Completed);
        abandonment.TryGetResult(out var abandonedEvents).ShouldEqual(state == OpportunityPlanState.Abandoned);
        var events = state == OpportunityPlanState.Completed ? completedEvents : abandonedEvents;
        events!.Count().ShouldEqual(0);
        plan.HasActiveAllocations(_adoptedAt).ShouldBeFalse();
    }

    [Fact]
    public void should_refuse_to_close_a_plan_from_another_workspace()
    {
        var plan = Plan() with { WorkspaceId = new(Guid.NewGuid()) };

        new CompleteOpportunityPlan(_workspace.Id, plan.Id).Handle(_workspace, plan).TryGetResult(out _).ShouldBeFalse();
        new AbandonOpportunityPlan(_workspace.Id, plan.Id).Handle(_workspace, plan).TryGetResult(out _).ShouldBeFalse();
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(1)]
    public void should_release_intended_allocations_at_the_evidence_deadline(int secondsFromDeadline)
    {
        var plan = Plan();
        var now = plan.ValidUntil.AddSeconds(secondsFromDeadline);
        var result = new MarkOpportunityPlanStale(_workspace.Id, plan.Id).Handle(_workspace, plan, new FixedTime(now));

        plan.HasActiveAllocations(now).ShouldEqual(secondsFromDeadline < 0);
        result.TryGetResult(out var events).ShouldEqual(secondsFromDeadline >= 0);
        if (secondsFromDeadline >= 0) events!.Single().Event.ShouldBeOfExactType<OpportunityPlanEvidenceExpired>();
    }

    [Fact]
    public void should_export_allocations_without_restricted_evidence()
    {
        var plan = Plan();
        var exported = OpportunityPlanExport.From(plan);

        exported.Evidence.ShouldBeNull();
        exported.ValidUntil.ShouldBeNull();
        exported.GoldBudgetCopper.ShouldEqual(250L);
        exported.ItemClaims.Single().ShouldEqual(plan.ItemClaims.Single());
    }

    OpportunityPlans Plan()
    {
        var market = MarketKey.For("eu", "classic", "example");
        var key = $"{MarketItemId.For(market, 123).Value:D}~Research";
        var deadline = _adoptedAt.AddHours(1);
        var source = AuctionatorScanProvider.Id;
        return new(OpportunityPlanId.For(_workspace.Id, key), _workspace.Id, key,
            new(market, "Research", 123, "generic-v1", _adoptedAt),
            new(Guid.NewGuid().ToString("D"), source, "local-snapshot", "build", _adoptedAt, _adoptedAt, deadline, [source], ["local-snapshot"]),
            deadline, [new(123, 2)], 250L, _adoptedAt, OpportunityPlanState.Saved, false);
    }

    sealed class FixedTime(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
