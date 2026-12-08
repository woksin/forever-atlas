using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Inventory.MailRouting;
using ForeverAtlas.Inventory.MailRouting.Defining;
using ForeverAtlas.Inventory.MailRouting.Updating;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Creation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ForeverAtlas.Specs.Inventory.MailRouting.Updating.for_UpdateMailRoutingRule;

public class when_updating_with_read_protection_capped : Specification
{
    [Theory]
    [InlineData("Off", false)]
    [InlineData("Off", true)]
    [InlineData("Measure", false)]
    [InlineData("Measure", true)]
    public async Task should_require_protection_for_an_existing_item_rules_membership_check(string maximumMode, bool ruleExists)
    {
        await using var scenario = new CommandScenario<UpdateMailRoutingRule>();
        scenario.Services.AddSingleton<IConfiguration>(new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["ReadProtection:MaximumMode"] = maximumMode }).Build());
        var workspace = WorkspaceId.New();
        var destination = CharacterId.New();
        var rule = new MailRoutingRuleId(Guid.NewGuid());
        if (ruleExists)
        {
            scenario.Given.ForEventSource(workspace).Events(
                new WorkspaceCreated(new("Personal"), false), new WorkspaceImportIndexed(ImportBatchId.For(workspace, "initial"), [destination.Value]));
            scenario.Given.ForEventSource(rule).Events(new MailRoutingRuleDefined(workspace, "Materials", MailRoutingMatch.Item, [1], null, destination, 0, 0));
        }

        var command = new UpdateMailRoutingRule(rule, "Updated", MailRoutingMatch.Item, [1], null, destination, new(0), new(0));

        var result = await scenario.Execute(command);

        if (ruleExists)
        {
            result.HasExceptions.ShouldBeTrue();
            result.IsRetryable.ShouldBeFalse();
        }
        else
        {
            result.HasExceptions.ShouldBeFalse();
            result.ValidationResults.ShouldContain(error => error.Members.Contains(nameof(command.RuleId), StringComparer.OrdinalIgnoreCase));
        }

        await scenario.ShouldNotHaveAppendedEvents();
    }
}
