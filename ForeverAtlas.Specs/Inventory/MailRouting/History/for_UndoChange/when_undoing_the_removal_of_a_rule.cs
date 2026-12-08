using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.Events;
using Cratis.Types;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Inventory.MailRouting;
using ForeverAtlas.Inventory.MailRouting.Defining;
using ForeverAtlas.Inventory.MailRouting.History;
using ForeverAtlas.Inventory.MailRouting.Listing;
using ForeverAtlas.Inventory.MailRouting.Removing;
using ForeverAtlas.Inventory.MailRouting.Restoring;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Journal;
using ForeverAtlas.Workspaces.Changes.Undoing;
using ForeverAtlas.Workspaces.Workspace.Creation;
using Microsoft.Extensions.DependencyInjection;

namespace ForeverAtlas.Specs.Inventory.MailRouting.History.for_UndoChange;

public class when_undoing_the_removal_of_a_rule : Specification
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task should_restore_the_rule_as_entered_only_if_there_is_room(bool atLimit)
    {
        await using var scenario = new CommandScenario<UndoChange>();
        // Given events occur at the scenario's own occurrence clock, not at the command clock set below.
        var definedAt = new Cratis.Chronicle.Testing.ScenarioTime().Now;
        scenario.Clock(definedAt);
        scenario.Services.AddSingleton<IInstancesOf<IRecentChangeSource>>(
            new KnownInstancesOf<IRecentChangeSource>(new MailRoutingRuleChangeSource()));
        var workspace = WorkspaceId.New();
        var rule = MailRoutingRuleId.New();
        var defined = new MailRoutingRuleDefined(workspace, "Cloth", MailRoutingMatch.ItemList, [12, 34], null, CharacterId.New(), 1, 2);
        scenario.Given.ForEventSource(workspace).Events(new WorkspaceCreated(new("Personal"), false));
        scenario.Given.ForEventSource(rule).Events(defined, new MailRoutingRuleRemoved());
        if (atLimit)
        {
            for (var index = 0; index < MailRoutingLimits.MaxRulesPerWorkspace; index++)
            {
                var otherRule = MailRoutingRuleId.New();
                var state = MailRoutingRule.Reduce(defined, null, EventContext.EmptyWithEventSourceId(otherRule) with { Occurred = definedAt });
                scenario.Given.ForEventSource(otherRule).ReadModel(state);
            }
        }

        // Workspace creation and definition precede the removal at sequence 2.
        var result = await scenario.Execute(new UndoChange(workspace, 2, rule.Value));

        if (atLimit)
        {
            result.ValidationResults.ShouldContain(error => error.Reason == ValidationResultReason.Rule && error.ReasonDetail is null &&
                error.Members.Contains(nameof(UndoChange.ChangeId), StringComparer.OrdinalIgnoreCase));
            await scenario.ShouldNotHaveAppendedEvents();
            return;
        }

        result.ShouldBeSuccessful();
        await scenario.ShouldHaveAppendedEventsInOrder(
            new MailRoutingRuleRestored(workspace, defined.Name, defined.Match, defined.ItemIds, defined.PlanId, defined.DestinationId,
                defined.KeepOnSource, defined.Priority, definedAt), new StreamChangeUndone(2));
        scenario.AppendedEvents.All(entry => entry.Event.Context.EventSourceId == (EventSourceId)rule).ShouldBeTrue();
    }
}
