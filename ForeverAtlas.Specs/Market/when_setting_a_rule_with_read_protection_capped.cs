using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Arc.Validation;
using ForeverAtlas.Market.Deals.BuyRules;
using ForeverAtlas.Market.Deals.BuyRules.Setting;
using ForeverAtlas.Market.Selling.PostingRules.Setting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Creation;
using ForeverAtlas.Workspaces.Workspace.Deletion;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ForeverAtlas.Specs.Market;

public class when_setting_a_rule_with_read_protection_capped : Specification
{
    [Theory]
    [InlineData("Off", true)]
    [InlineData("Measure", true)]
    [InlineData("Off", false)]
    public Task should_check_the_workspace_before_requiring_protection_for_a_buy_rule(string maximumMode, bool activeWorkspace)
    {
        var workspace = WorkspaceId.New();
        var command = new SetBuyRule(workspace, new(new(1, null, null), BuyRule.Fixed, 100, null, 1, null));
        return ShouldRespectWorkspaceAndProtection(command, workspace, maximumMode, activeWorkspace);
    }

    [Theory]
    [InlineData("Off", true)]
    [InlineData("Measure", true)]
    [InlineData("Off", false)]
    public Task should_check_the_workspace_before_requiring_protection_for_a_posting_rule(string maximumMode, bool activeWorkspace)
    {
        var workspace = WorkspaceId.New();
        var command = new SetPostingRule(workspace, new(new(1, null, null), "copper", 1, "fixed", 50, 10_000, 100, 200, 12, 1, 1, 0));
        return ShouldRespectWorkspaceAndProtection(command, workspace, maximumMode, activeWorkspace);
    }

    static async Task ShouldRespectWorkspaceAndProtection<TCommand>(TCommand command, WorkspaceId workspace, string maximumMode, bool activeWorkspace)
        where TCommand : class
    {
        await using var scenario = new CommandScenario<TCommand>();
        scenario.Services.AddSingleton<IConfiguration>(new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["ReadProtection:MaximumMode"] = maximumMode }).Build());
        scenario.Given.ForEventSource(workspace).Events(new WorkspaceCreated(new("Personal"), false));
        if (!activeWorkspace)
            scenario.Given.ForEventSource(workspace).Events(new WorkspaceDeleted());

        var result = await scenario.Execute(command, TestContext.Current.CancellationToken);

        if (activeWorkspace)
        {
            result.ShouldHaveExceptions();
            result.IsMissingHandler.ShouldBeFalse();
            result.IsRetryable.ShouldBeFalse();
            result.ValidationResults.ShouldBeEmpty();
        }
        else
        {
            result.ShouldBeRejected();
            result.ShouldNotHaveExceptions();
            result.ValidationResults.ShouldContain(finding =>
                finding.Reason == ValidationResultReason.Rule && finding.Members.SequenceEqual(new[] { "workspaceId" }));
        }

        await scenario.ShouldNotHaveAppendedEvents();
    }
}
