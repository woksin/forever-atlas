using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Arc.Validation;
using Cratis.Types;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Identity;
using ForeverAtlas.Goals.Tree;
using ForeverAtlas.Goals.Tree.Defining;
using ForeverAtlas.Goals.Tree.Editing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Creation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ForeverAtlas.Specs.Goals.Tree;

public class when_goal_owner_checks_cannot_be_protected : Specification
{
    [Theory]
    [InlineData(ReadProtectionMode.Off, false)]
    [InlineData(ReadProtectionMode.Off, true)]
    [InlineData(ReadProtectionMode.Measure, false)]
    [InlineData(ReadProtectionMode.Measure, true)]
    public async Task should_validate_the_definition_before_requiring_protection_for_its_owner(ReadProtectionMode maximumMode, bool hasMissingParent)
    {
        await using var scenario = new CommandScenario<DefineAccountGoal>();
        var (workspace, owner, mapper) = GivenRoster(scenario, maximumMode);
        var goal = new AccountGoalId(Guid.NewGuid());
        var parent = hasMissingParent ? new AccountGoalId(Guid.NewGuid()) : null;

        var result = await scenario.Execute(new(workspace, goal, "Train", new(GoalMeasure.Level, Amount: 40), [owner], null, parent, []),
            TestContext.Current.CancellationToken);

        if (hasMissingParent)
        {
            result.ShouldBeRejected();
            result.ShouldNotHaveExceptions();
            result.ValidationResults.ShouldContain(error =>
                error.Reason == ValidationResultReason.Rule && error.Members.SequenceEqual(["parentId"]));
            await scenario.ShouldNotHaveAppendedEvents();
            return;
        }

        await ShouldRefuseUnprotectedRosterRead(scenario, result, mapper);
    }

    [Theory]
    [InlineData(ReadProtectionMode.Off, false)]
    [InlineData(ReadProtectionMode.Off, true)]
    [InlineData(ReadProtectionMode.Measure, false)]
    [InlineData(ReadProtectionMode.Measure, true)]
    public async Task should_require_protection_for_an_unchanged_owner_but_not_for_an_ownerless_edit(ReadProtectionMode maximumMode, bool keepOwner)
    {
        await using var scenario = new CommandScenario<EditAccountGoal>();
        var (workspace, owner, mapper) = GivenRoster(scenario, maximumMode);
        var goal = new AccountGoalId(Guid.NewGuid());
        scenario.Given.ForEventSource(workspace).Events(new AccountGoalDefined(goal, "Train", GoalTarget.Manual, [owner], null, null, []));

        var result = await scenario.Execute(new(workspace, goal, GoalTarget.Manual, keepOwner ? [owner] : [], null),
            TestContext.Current.CancellationToken);

        if (keepOwner)
        {
            await ShouldRefuseUnprotectedRosterRead(scenario, result, mapper);
            return;
        }

        result.ShouldBeSuccessful();
        await scenario.ShouldHaveAppendedEvent<EditAccountGoal, AccountGoalEdited>(workspace,
            fact => fact.GoalId == goal && fact.Owners.Length == 0);
    }

    static (WorkspaceId Workspace, CharacterId Owner, ICommandExceptionMapper Mapper) GivenRoster<TCommand>(
        CommandScenario<TCommand> scenario, ReadProtectionMode maximumMode)
    {
        scenario.Services.AddSingleton<IConfiguration>(new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["ReadProtection:MaximumMode"] = maximumMode.ToString() }).Build());
        // Observe the typed refusal without changing the result Arc returns or matching its message.
        var mapper = Substitute.For<ICommandExceptionMapper>();
        scenario.Services.AddSingleton<IInstancesOf<ICommandExceptionMapper>>(new KnownInstancesOf<ICommandExceptionMapper>(mapper));
        var workspace = WorkspaceId.New();
        var owner = CharacterId.New();
        scenario.Given.ForEventSource(workspace).Events(new WorkspaceCreated(new("Personal"), false));
        scenario.Given.ForEventSource(owner).Events(new CharacterObserved(
            workspace, ImportBatchId.New(), "fixture-account", "fixture-key", "Fixture Mage",
            "Mage", "Human", 12, null, GameRegion.Unknown, GameRuleset.Unknown, DateTimeOffset.UnixEpoch, false));
        return (workspace, owner, mapper);
    }

    static async Task ShouldRefuseUnprotectedRosterRead<TCommand>(CommandScenario<TCommand> scenario, CommandResult result, ICommandExceptionMapper mapper)
        where TCommand : class
    {
        result.ShouldHaveExceptions();
        mapper.Received(1).TryMap(Arg.Is<CommandContext>(context => context.Type == typeof(TCommand)),
            Arg.Any<ProtectedDecisionReadRequiresProtectedCommand>(), out Arg.Any<CommandResult?>());
        await scenario.ShouldNotHaveAppendedEvents();
    }
}
