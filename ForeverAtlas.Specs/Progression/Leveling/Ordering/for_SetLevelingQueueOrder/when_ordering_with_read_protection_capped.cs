using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Arc.Validation;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Leveling.Ordering;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Creation;
using ForeverAtlas.Workspaces.Workspace.Deletion;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ForeverAtlas.Specs.Progression.Leveling.Ordering.for_SetLevelingQueueOrder;

public class when_ordering_with_read_protection_capped : Specification
{
    [Theory]
    [InlineData("Off", false)]
    [InlineData("Off", true)]
    [InlineData("Measure", false)]
    [InlineData("Measure", true)]
    public async Task should_require_protection_for_a_nonempty_order_even_when_unchanged(string maximumMode, bool unchanged)
    {
        await using var scenario = ScenarioWithCap(maximumMode);
        var workspace = WorkspaceId.New();
        var character = CharacterId.New();
        scenario.Given.ForEventSource(workspace).Events(new WorkspaceCreated(new("Personal"), false));
        if (unchanged)
            scenario.Given.ForEventSource(workspace).Events(new LevelingQueueOrderSet([character]));
        scenario.Given.ForEventSource(character).Events(new CharacterObserved(
            workspace, ImportBatchId.For(workspace, "initial"), "account", "alt", "Alt", null, null, 12, null, "eu", "forever", DateTimeOffset.UnixEpoch, false));

        var result = await scenario.Execute(new(workspace, [character]), TestContext.Current.CancellationToken);

        result.ShouldHaveExceptions();
        result.IsRetryable.ShouldBeFalse();
        result.ValidationResults.ShouldBeEmpty();
        await scenario.ShouldNotHaveAppendedEvents();
    }

    [Theory]
    [InlineData("Off")]
    [InlineData("Measure")]
    public async Task should_refuse_an_inactive_workspace_before_requiring_protection(string maximumMode)
    {
        await using var scenario = ScenarioWithCap(maximumMode);
        var workspace = WorkspaceId.New();
        scenario.Given.ForEventSource(workspace).Events(new WorkspaceCreated(new("Personal"), false), new WorkspaceDeleted());

        var result = await scenario.Execute(new(workspace, [CharacterId.New()]), TestContext.Current.CancellationToken);

        result.ShouldBeRejected();
        result.ShouldNotHaveExceptions();
        result.ValidationResults.ShouldContain(finding =>
            finding.Reason == ValidationResultReason.Rule && finding.Members.SequenceEqual(new[] { "workspaceId" }));
        await scenario.ShouldNotHaveAppendedEvents();
    }

    [Theory]
    [InlineData("Off", false)]
    [InlineData("Off", true)]
    [InlineData("Measure", false)]
    [InlineData("Measure", true)]
    public async Task should_allow_an_empty_order_without_character_reads(string maximumMode, bool hasOrder)
    {
        await using var scenario = ScenarioWithCap(maximumMode);
        var workspace = WorkspaceId.New();
        scenario.Given.ForEventSource(workspace).Events(new WorkspaceCreated(new("Personal"), false));
        if (hasOrder)
            scenario.Given.ForEventSource(workspace).Events(new LevelingQueueOrderSet([CharacterId.New()]));

        var result = await scenario.Execute(new(workspace, []), TestContext.Current.CancellationToken);

        result.ShouldBeSuccessful();
        if (hasOrder)
            await scenario.ShouldHaveAppendedEvent<SetLevelingQueueOrder, LevelingQueueOrderSet>(workspace, order => order.CharacterIds.Length == 0);
        else
            await scenario.ShouldNotHaveAppendedEvents();
    }

    static CommandScenario<SetLevelingQueueOrder> ScenarioWithCap(string maximumMode)
    {
        var scenario = new CommandScenario<SetLevelingQueueOrder>();
        scenario.Services.AddSingleton<IConfiguration>(new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["ReadProtection:MaximumMode"] = maximumMode }).Build());
        return scenario;
    }
}
