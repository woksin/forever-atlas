using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Arc.Validation;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Leveling.Ordering;
using ForeverAtlas.Progression.Leveling.TargetSetting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Creation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ForeverAtlas.Specs.Progression.Leveling.TargetSetting.for_SetLevelingTarget;

public class when_setting_the_same_target_with_read_protection_capped : Specification
{
    [Theory]
    [InlineData("Off", false)]
    [InlineData("Off", true)]
    [InlineData("Measure", false)]
    [InlineData("Measure", true)]
    public async Task should_check_the_queue_before_requiring_protection_even_for_an_unchanged_target(string maximumMode, bool queued)
    {
        await using var scenario = new CommandScenario<SetLevelingTarget>();
        scenario.Services.AddSingleton<IConfiguration>(new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["ReadProtection:MaximumMode"] = maximumMode }).Build());
        var workspace = WorkspaceId.New();
        var character = CharacterId.New();
        var now = new DateTimeOffset(2031, 5, 4, 0, 0, 0, TimeSpan.Zero);
        scenario.Clock(now);
        scenario.Given.ForEventSource(workspace).Events(
            new WorkspaceCreated(new("Personal"), false),
            new LevelingQueueOrderSet(queued ? [character] : []),
            new LevelingTargetSet(workspace, new(character, 14, "2031-06-01")));
        scenario.Given.ForEventSource(character).Events(new CharacterObserved(
            workspace, ImportBatchId.For(workspace, "initial"), "account", "alt", "Alt", null, null, 12, null, "eu", "forever", now, false));

        var result = await scenario.Execute(new(workspace, character, new(14), new("2031-06-01")), TestContext.Current.CancellationToken);

        if (queued)
        {
            result.ShouldHaveExceptions();
            result.IsRetryable.ShouldBeFalse();
            result.ValidationResults.ShouldBeEmpty();
        }
        else
        {
            result.ShouldBeRejected();
            result.ShouldNotHaveExceptions();
            var finding = result.ValidationResults.Single();
            finding.Reason.ShouldEqual(ValidationResultReason.Rule);
            finding.Members.ShouldEqual(new[] { "characterId" });
        }

        await scenario.ShouldNotHaveAppendedEvents();
    }
}
