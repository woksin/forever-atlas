using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Arc.Validation;
using Cratis.Types;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Identity;
using ForeverAtlas.Goals.Tree;
using ForeverAtlas.Goals.Tree.Archiving;
using ForeverAtlas.Goals.Tree.BulkEditing;
using ForeverAtlas.Goals.Tree.Completing;
using ForeverAtlas.Goals.Tree.Defining;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes.BulkEditing;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Creation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ForeverAtlas.Specs.Goals.Tree.BulkEditing.for_ApplyGoalBulkEdit;

public class when_applying_a_bulk_edit : Specification
{
    [Theory]
    [InlineData(GoalBulkEditAction.Done)]
    [InlineData(GoalBulkEditAction.Archive)]
    public async Task should_append_one_fact_per_goal_and_the_group_marker(GoalBulkEditAction action)
    {
        await using var scenario = new CommandScenario<ApplyGoalBulkEdit>();
        var (workspace, first) = GivenOwnerlessGoal(scenario, ReadProtectionMode.On);
        var second = new AccountGoalId(Guid.NewGuid());
        scenario.Given.ForEventSource(workspace).Events(new AccountGoalDefined(second, "Bank", GoalTarget.Manual, [], null, null, []));

        var result = await scenario.Execute(new(workspace, action, [first, second]), TestContext.Current.CancellationToken);

        result.ShouldBeSuccessful();
        foreach (var goal in new[] { first, second })
        {
            if (action == GoalBulkEditAction.Done)
                await scenario.ShouldHaveAppendedEvent<ApplyGoalBulkEdit, AccountGoalCompletionMarked>(workspace, fact => fact.GoalId == goal && fact.Completed);
            else
                await scenario.ShouldHaveAppendedEvent<ApplyGoalBulkEdit, AccountGoalArchived>(workspace, fact => fact.GoalId == goal);
        }

        await scenario.ShouldHaveAppendedEvent<ApplyGoalBulkEdit, BulkEditRecorded>(workspace, marker => marker.ChangeCount == 2 && marker.StreamIds.Length == 0);
    }

    [Fact]
    public async Task should_refuse_the_whole_edit_when_one_goal_is_unknown()
    {
        await using var scenario = new CommandScenario<ApplyGoalBulkEdit>();
        var (workspace, goal) = GivenOwnerlessGoal(scenario, ReadProtectionMode.On);

        var result = await scenario.Execute(new(workspace, GoalBulkEditAction.Archive, [goal, new AccountGoalId(Guid.NewGuid())]),
            TestContext.Current.CancellationToken);

        result.ShouldBeRejected();
        await scenario.ShouldNotHaveAppendedEvents();
    }

    [Theory]
    [InlineData(ReadProtectionMode.Off, false)]
    [InlineData(ReadProtectionMode.Off, true)]
    [InlineData(ReadProtectionMode.Measure, false)]
    [InlineData(ReadProtectionMode.Measure, true)]
    public async Task should_require_protection_only_after_the_character_index_hit(ReadProtectionMode maximumMode, bool indexed)
    {
        await using var scenario = new CommandScenario<ApplyGoalBulkEdit>();
        // Observe the typed refusal without changing the result Arc returns or matching its message.
        var mapper = Substitute.For<ICommandExceptionMapper>();
        scenario.Services.AddSingleton<IInstancesOf<ICommandExceptionMapper>>(new KnownInstancesOf<ICommandExceptionMapper>(mapper));
        var (workspace, goal) = GivenOwnerlessGoal(scenario, maximumMode);
        var owner = CharacterId.New();
        var batch = ImportBatchId.New();
        if (indexed) scenario.Given.ForEventSource(workspace).Events(new WorkspaceImportIndexed(batch, [owner.Value]));
        // A stored detail would reject this archived character before any roster check could mask the missing guard.
        scenario.Given.ForEventSource(owner).Events(
            new CharacterObserved(workspace, batch, "account", "alt", "Alt", null, null, 12, null, "eu", "forever", DateTimeOffset.UnixEpoch, false),
            new CharacterArchived(workspace));

        var result = await scenario.Execute(new(workspace, GoalBulkEditAction.Owners, [goal], [owner]), TestContext.Current.CancellationToken);

        if (indexed)
        {
            result.ShouldHaveExceptions();
            result.IsRetryable.ShouldBeFalse();
            result.ValidationResults.ShouldBeEmpty();
            mapper.Received(1).TryMap(Arg.Is<CommandContext>(context => context.Type == typeof(ApplyGoalBulkEdit)),
                Arg.Any<ProtectedDecisionReadRequiresProtectedCommand>(), out Arg.Any<CommandResult?>());
        }
        else
        {
            result.ShouldBeRejected();
            result.ShouldNotHaveExceptions();
            result.ValidationResults.ShouldContain(finding =>
                finding.Reason == ValidationResultReason.Rule && finding.Members.SequenceEqual(["workspaceId"]));
        }

        await scenario.ShouldNotHaveAppendedEvents();
    }

    static (WorkspaceId Workspace, AccountGoalId Goal) GivenOwnerlessGoal(CommandScenario<ApplyGoalBulkEdit> scenario, ReadProtectionMode maximumMode)
    {
        scenario.Services.AddSingleton<IConfiguration>(new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["ReadProtection:MaximumMode"] = maximumMode.ToString() }).Build());
        scenario.Services.AddSingleton(TimeProvider.System);
        var workspace = WorkspaceId.New();
        var goal = new AccountGoalId(Guid.NewGuid());
        scenario.Given.ForEventSource(workspace).Events(
            new WorkspaceCreated(new("Personal"), false),
            new AccountGoalDefined(goal, "Train", GoalTarget.Manual, [], null, null, []));
        return (workspace, goal);
    }
}
