using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Inventory.MailRouting;
using ForeverAtlas.Inventory.MailRouting.Defining;
using ForeverAtlas.Inventory.MailRouting.Updating;
using ForeverAtlas.Workshop.Production;
using ForeverAtlas.Workshop.Production.Plan;
using ForeverAtlas.Workshop.Production.Saving;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Creation;

namespace ForeverAtlas.Specs.Inventory.MailRouting;

public class when_referencing_a_resource_from_another_workspace : Specification
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task should_not_create_a_rule(bool foreignPlan)
    {
        await using var scenario = new CommandScenario<DefineMailRoutingRule>();
        var (workspace, _, destination, plan) = Seed(scenario, foreignPlan);
        var command = new DefineMailRoutingRule(workspace, "Materials", MailRoutingMatch.SavedPlanInputs, [], plan, destination, new(0), new(0));

        var result = await scenario.Execute(command);

        var rejectedMember = foreignPlan ? nameof(command.PlanId) : nameof(command.DestinationId);
        result.ValidationResults.ShouldContain(error => error.Members.Contains(rejectedMember, StringComparer.OrdinalIgnoreCase));
        await scenario.ShouldNotHaveAppendedEvents();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task should_not_retarget_an_existing_rule(bool foreignPlan)
    {
        await using var scenario = new CommandScenario<UpdateMailRoutingRule>();
        var (workspace, owned, destination, plan) = Seed(scenario, foreignPlan);
        var rule = new MailRoutingRuleId(Guid.NewGuid());
        scenario.Given.ForEventSource(rule).Events(new MailRoutingRuleDefined(workspace, "Materials", MailRoutingMatch.Item, [1], null, owned, 0, 0));
        var command = new UpdateMailRoutingRule(rule, "Materials", MailRoutingMatch.SavedPlanInputs, [], plan, destination, new(0), new(0));

        var result = await scenario.Execute(command);

        var rejectedMember = foreignPlan ? nameof(command.PlanId) : nameof(command.DestinationId);
        result.ValidationResults.ShouldContain(error => error.Members.Contains(rejectedMember, StringComparer.OrdinalIgnoreCase));
        await scenario.ShouldNotHaveAppendedEvents();
    }

    static (WorkspaceId Workspace, CharacterId Owned, CharacterId Destination, PlanId Plan) Seed<TCommand>(CommandScenario<TCommand> scenario, bool foreignPlan)
    {
        var workspace = WorkspaceId.New();
        var other = WorkspaceId.New();
        var owned = CharacterId.New();
        var foreign = CharacterId.New();
        var plan = PlanId.New();
        scenario.Given.ForEventSource(workspace).Events(
            new WorkspaceCreated(new("Personal"), false), new WorkspaceImportIndexed(ImportBatchId.For(workspace, "initial"), [owned.Value]));
        scenario.Given.ForEventSource(other).Events(
            new WorkspaceCreated(new("Other"), false), new WorkspaceImportIndexed(ImportBatchId.For(other, "initial"), [foreign.Value]));
        var snapshot = new PlanSnapshot(new(1, 1, "market", null), 1, "Craft", 1, "catalog",
            new(ProductionPlan.Ready, 1, "Craft", 1, null, string.Empty, string.Empty, 0, 0, 0, [], [], [], [], []), []);
        scenario.Given.ForEventSource(plan).Events(new PlanSaved(foreignPlan ? other : workspace, "Craft", snapshot, Guid.NewGuid(), string.Empty));
        return (workspace, owned, foreignPlan ? owned : foreign, plan);
    }
}
