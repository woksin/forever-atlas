using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Inventory.MailRouting;
using ForeverAtlas.Inventory.MailRouting.Defining;
using ForeverAtlas.Inventory.MailRouting.Listing;
using ForeverAtlas.Inventory.MailRouting.Updating;
using ForeverAtlas.Workshop.Production;
using ForeverAtlas.Workshop.Production.Listing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Specs.Inventory.MailRouting;

public class when_referencing_a_resource_from_another_workspace : Specification
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task should_not_create_a_rule(bool foreignPlan)
    {
        var (rule, reads, destination, plan) = Scenario(foreignPlan);
        var command = new DefineMailRoutingRule(rule.WorkspaceId, rule.Name, MailRoutingMatch.SavedPlanInputs, [], plan, destination, 0, 0);

        var result = await command.Provide(Substitute.For<IReadModels>(), reads);

        var rejectedMember = foreignPlan ? nameof(command.PlanId) : nameof(command.DestinationId);
        (result.TryGetError(out var error) && error.Members.Contains(rejectedMember, StringComparer.OrdinalIgnoreCase)).ShouldBeTrue();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task should_not_retarget_an_existing_rule(bool foreignPlan)
    {
        var (rule, reads, destination, plan) = Scenario(foreignPlan);
        var command = new UpdateMailRoutingRule(rule.Id, rule.Name, MailRoutingMatch.SavedPlanInputs, [], plan, destination, 0, 0);

        var result = await command.Handle(rule, reads);

        var rejectedMember = foreignPlan ? nameof(command.PlanId) : nameof(command.DestinationId);
        (result.TryGetError(out var error) && error.Members.Contains(rejectedMember, StringComparer.OrdinalIgnoreCase)).ShouldBeTrue();
    }

    static (MailRoutingRule Rule, IDecisionReads Reads, CharacterId Destination, PlanId Plan) Scenario(bool foreignPlan)
    {
        var owned = CharacterId.New();
        var foreign = CharacterId.New();
        var scope = new WorkspaceContents(WorkspaceId.New(), false, [owned.Value], []);
        var other = new WorkspaceContents(WorkspaceId.New(), false, [foreign.Value], []);
        var rule = new MailRoutingRule(new(Guid.NewGuid()), scope.Id, "Materials", MailRoutingMatch.Item, [1], null, owned, 0, 0, DateTimeOffset.UnixEpoch);
        var plan = new SavedPlan(new(Guid.NewGuid()), foreignPlan ? other.Id : scope.Id, "Craft", null!, Guid.NewGuid(), string.Empty, [], DateTimeOffset.UnixEpoch, false);
        var reads = Substitute.For<IDecisionReads>();
        reads.Get<WorkspaceContents>(scope.Id.Value).Returns(DecisionRead<WorkspaceContents>.Unprotected(scope.Id.Value, scope));
        reads.Get<SavedPlan>(plan.Id.Value).Returns(DecisionRead<SavedPlan>.Unprotected(plan.Id.Value, plan));
        return (rule, reads, foreignPlan ? owned : foreign, plan.Id);
    }
}
