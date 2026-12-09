using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Arc.Validation;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Inventory.MailRouting;
using ForeverAtlas.Inventory.MailRouting.Defining;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Creation;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Specs.Inventory.MailRouting.Defining.for_DefineMailRoutingRule;

public class when_there_is_room_for_a_rule : Specification
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task should_record_a_rule_only_while_the_destination_belongs_to_its_workspace(bool deletesWorkspace)
    {
        await using var scenario = new CommandScenario<DefineMailRoutingRule>();
        var workspace = WorkspaceId.New();
        var destination = CharacterId.New();
        var rule = new MailRoutingRuleId(Guid.NewGuid());
        scenario.PinGeneratedValue("id", rule);
        scenario.Given.ForEventSource(workspace).Events(
            new WorkspaceCreated(new("Personal"), false), new WorkspaceImportIndexed(ImportBatchId.For(workspace, "initial"), [destination.Value]));
        if (deletesWorkspace) scenario.AppendConcurrently(workspace, new WorkspaceDeleted());
        var command = new DefineMailRoutingRule(workspace, "Materials", MailRoutingMatch.Item, [123], null, destination, new(4), new(2));

        var result = await scenario.Execute(command);

        if (deletesWorkspace)
        {
            result.ValidationResults.ShouldContain(error => error.Reason == ValidationResultReason.ConcurrencyViolation);
            await scenario.ShouldNotHaveAppendedEvents();
            return;
        }

        result.ShouldBeSuccessful();
        await scenario.ShouldHaveAppendedEvent<DefineMailRoutingRule, MailRoutingRuleDefined>(rule,
            defined => defined.WorkspaceId == workspace && defined.DestinationId == destination &&
                defined.KeepOnSource == 4 && defined.Priority == 2);
    }
}
