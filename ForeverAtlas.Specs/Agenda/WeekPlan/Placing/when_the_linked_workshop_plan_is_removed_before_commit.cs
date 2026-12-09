using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Arc.Validation;
using ForeverAtlas.Agenda.WeekPlan;
using ForeverAtlas.Agenda.WeekPlan.Placing;
using ForeverAtlas.Workshop.Production;
using ForeverAtlas.Workshop.Production.Archiving;
using ForeverAtlas.Workshop.Production.Plan;
using ForeverAtlas.Workshop.Production.Saving;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Creation;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Specs.Agenda.WeekPlan.Placing;

public class when_the_linked_workshop_plan_is_removed_before_commit : Specification
{
    readonly CommandScenario<PlaceWeekBlock> _scenario = new();
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly PlanId _plan = PlanId.New();
    CommandResult _result = null!;

    void Establish()
    {
        _scenario.PinGeneratedValue("id", WeekBlockId.New());
        var snapshot = new PlanSnapshot(new(1, 1, "market", null), 1, "Craft", 1, "catalog",
            new(ProductionPlan.Ready, 1, "Craft", 1, null, string.Empty, string.Empty, 0, 0, 0, [], [], [], [], []), []);
        _scenario.Given.ForEventSource(_workspace).Events(new WorkspaceCreated(new("Personal"), false));
        _scenario.Given.ForEventSource(_plan).Events(
            new PlanSaved(_workspace, "Craft", snapshot, Guid.NewGuid(), string.Empty, DateTimeOffset.UnixEpoch), new PlanArchived());
        _scenario.AppendConcurrently(_plan, new WorkspaceItemRemoved());
    }

    async Task Because() => _result = await _scenario.Execute(new(
        _workspace, null, WeekBlockRules.Craft, "Craft", "2031-05-04", 0, 30, WeekBlockRules.WorkshopPlan, _plan.Value));

    [Fact]
    public void should_refuse_the_stale_plan_link() => _result.ValidationResults.ShouldContain(error =>
        error.Reason == ValidationResultReason.ConcurrencyViolation && error.ReasonDetail == "ReadChanged");

    [Fact]
    public Task should_not_append_the_block_or_workspace_index() => _scenario.ShouldNotHaveAppendedEvents();

    async Task Destroy() => await _scenario.DisposeAsync();
}
