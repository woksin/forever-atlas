using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Arc.Validation;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Inventory.MailRouting;
using ForeverAtlas.Inventory.MailRouting.Defining;
using ForeverAtlas.Inventory.MailRouting.Updating;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Creation;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Specs.Inventory.MailRouting.Updating.for_UpdateMailRoutingRule;

public class when_the_workspace_is_deleted_before_commit : Specification
{
    readonly CommandScenario<UpdateMailRoutingRule> _scenario = new();
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly CharacterId _destination = CharacterId.New();
    readonly MailRoutingRuleId _rule = new(Guid.NewGuid());
    CommandResult _result = null!;

    void Establish()
    {
        _scenario.Given.ForEventSource(_workspace).Events(
            new WorkspaceCreated(new("Personal"), false),
            new WorkspaceImportIndexed(ImportBatchId.For(_workspace, "initial"), [_destination.Value]));
        _scenario.Given.ForEventSource(_rule).Events(new MailRoutingRuleDefined(_workspace, "Materials", MailRoutingMatch.Item, [1], null, _destination, 0, 0));
        _scenario.AppendConcurrently(_workspace, new WorkspaceDeleted());
    }

    async Task Because() => _result = await _scenario.Execute(new(_rule, "Updated", MailRoutingMatch.Item, [1], null, _destination, new(0), new(0)));

    [Fact]
    public void should_refuse_the_stale_membership_decision() => _result.ValidationResults.ShouldContain(error =>
        error.Reason == ValidationResultReason.ConcurrencyViolation && error.ReasonDetail == "ReadChanged");

    [Fact]
    public Task should_not_append_the_update() => _scenario.ShouldNotHaveAppendedEvents();

    async Task Destroy() => await _scenario.DisposeAsync();
}
