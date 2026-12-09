using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.Events;
using Cratis.Types;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Inventory.MailRouting;
using ForeverAtlas.Inventory.MailRouting.Defining;
using ForeverAtlas.Inventory.MailRouting.History;
using ForeverAtlas.Inventory.MailRouting.Removing;
using ForeverAtlas.Inventory.MailRouting.Restoring;
using ForeverAtlas.Inventory.MailRouting.Updating;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Journal;
using ForeverAtlas.Workspaces.Changes.UndoingGroup;
using ForeverAtlas.Workspaces.Workspace.Creation;
using Microsoft.Extensions.DependencyInjection;

namespace ForeverAtlas.Specs.Inventory.MailRouting.History.for_UndoChanges;

public class when_undoing_two_changes_to_the_same_rule : Specification
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task should_undo_both_on_the_rule_stream_or_neither(bool firstWasRestore)
    {
        await using var scenario = new CommandScenario<UndoChanges>();
        scenario.Clock(DateTimeOffset.UnixEpoch);
        scenario.Services.AddSingleton<IInstancesOf<IRecentChangeSource>>(
            new KnownInstancesOf<IRecentChangeSource>(new MailRoutingRuleChangeSource()));
        var workspace = WorkspaceId.New();
        var rule = MailRoutingRuleId.New();
        var defined = new MailRoutingRuleDefined(workspace, "Cloth", MailRoutingMatch.ItemList, [12, 34], null, CharacterId.New(), 1, 2);
        var updated = new MailRoutingRuleUpdated("Materials", MailRoutingMatch.Item, [56], null, CharacterId.New(), 5, 7);
        object first = firstWasRestore
            ? new MailRoutingRuleRestored(workspace, defined.Name, defined.Match, defined.ItemIds, defined.PlanId, defined.DestinationId,
                defined.KeepOnSource, defined.Priority, DateTimeOffset.UnixEpoch)
            : defined;
        scenario.Given.ForEventSource(workspace).Events(new WorkspaceCreated(new("Personal"), false));
        scenario.Given.ForEventSource(rule).Events(first, updated);

        // Workspace creation is at sequence 0, followed by the two rule changes at 1 and 2.
        var result = await scenario.Execute(new UndoChanges(workspace, [1, 2], [rule.Value]));

        if (firstWasRestore)
        {
            result.ValidationResults.ShouldContain(error => error.Reason == ValidationResultReason.Rule && error.ReasonDetail is null &&
                error.Members.Contains(nameof(UndoChanges.ChangeIds), StringComparer.OrdinalIgnoreCase));
            await scenario.ShouldNotHaveAppendedEvents();
            return;
        }

        result.ShouldBeSuccessful();
        await scenario.ShouldHaveAppendedEventsInOrder(
            new MailRoutingRuleUpdated(defined.Name, defined.Match, defined.ItemIds, defined.PlanId, defined.DestinationId, defined.KeepOnSource, defined.Priority),
            new StreamChangeUndone(2), new MailRoutingRuleRemoved(), new StreamChangeUndone(1));
        scenario.AppendedEvents.All(entry => entry.Event.Context.EventSourceId == (EventSourceId)rule).ShouldBeTrue();
    }
}
