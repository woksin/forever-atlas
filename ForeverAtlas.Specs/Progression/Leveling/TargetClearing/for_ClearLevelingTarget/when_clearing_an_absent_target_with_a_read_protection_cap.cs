using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Arc.Validation;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Leveling.TargetClearing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Creation;
using ForeverAtlas.Workspaces.Workspace.Deletion;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ForeverAtlas.Specs.Progression.Leveling.TargetClearing.for_ClearLevelingTarget;

public class when_clearing_an_absent_target_with_a_read_protection_cap : Specification
{
    [Theory]
    [InlineData("On", true)]
    [InlineData("Off", true)]
    [InlineData("Measure", true)]
    [InlineData("Off", false)]
    [InlineData("Measure", false)]
    public async Task should_check_workspace_before_requiring_protection_even_when_there_is_no_target(string maximumMode, bool activeWorkspace)
    {
        await using var scenario = new CommandScenario<ClearLevelingTarget>();
        scenario.Services.AddSingleton<IConfiguration>(new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["ReadProtection:MaximumMode"] = maximumMode }).Build());
        var workspace = WorkspaceId.New();
        var character = CharacterId.New();
        var now = new DateTimeOffset(2031, 5, 4, 0, 0, 0, TimeSpan.Zero);
        scenario.Clock(now);
        scenario.Given.ForEventSource(workspace).Events(new WorkspaceCreated(new("Personal"), false));
        scenario.Given.ForEventSource(character).Events(new CharacterObserved(
            workspace, ImportBatchId.For(workspace, "initial"), "account", "alt", "Alt", null, null, 12, null, "eu", "forever", now, false));
        if (!activeWorkspace)
            scenario.Given.ForEventSource(workspace).Events(new WorkspaceDeleted());

        var result = await scenario.Execute(new(workspace, character), TestContext.Current.CancellationToken);

        if (!activeWorkspace)
        {
            result.ShouldBeRejected();
            result.ShouldNotHaveExceptions();
            result.ValidationResults.ShouldContain(finding =>
                finding.Reason == ValidationResultReason.Rule && finding.Members.SequenceEqual(new[] { "workspaceId" }));
        }
        else if (maximumMode == "On")
        {
            result.ShouldBeSuccessful();
        }
        else
        {
            result.ShouldHaveExceptions();
            result.IsRetryable.ShouldBeFalse();
            result.ValidationResults.ShouldBeEmpty();
        }

        await scenario.ShouldNotHaveAppendedEvents();
    }
}
