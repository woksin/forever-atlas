using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Arc.Validation;
using Cratis.Types;
using ForeverAtlas.Agenda.Reminders;
using ForeverAtlas.Agenda.Reminders.Creating;
using ForeverAtlas.Today.WelcomeBack.Reconciling;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Creation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ForeverAtlas.Specs.Today.WelcomeBack.Reconciling.for_ReconcileAgenda;

public class when_read_protection_is_capped : Specification
{
    static readonly DateTimeOffset _due = DateTimeOffset.UnixEpoch;

    [Theory]
    [InlineData(ReadProtectionMode.Off)]
    [InlineData(ReadProtectionMode.Measure)]
    public async Task should_refuse_to_reconcile_a_due_reminder_without_an_owner(ReadProtectionMode maximumMode)
    {
        await using var scenario = new CommandScenario<ReconcileAgenda>();
        var workspace = GivenWorkspace(scenario, maximumMode);
        var reminder = ReminderId.New();
        scenario.Given.ForEventSource(reminder).Events(new ReminderCreated(workspace, null, "Restock", _due));

        // Observe the typed refusal while letting Arc produce its normal exception result.
        var mapper = Substitute.For<ICommandExceptionMapper>();
        scenario.Services.AddSingleton<IInstancesOf<ICommandExceptionMapper>>(new KnownInstancesOf<ICommandExceptionMapper>(mapper));

        var result = await scenario.Execute(new(workspace, [new(reminder.Value, _due, null)], null, null),
            TestContext.Current.CancellationToken);

        result.ShouldHaveExceptions();
        mapper.Received(1).TryMap(Arg.Is<CommandContext>(context => context.Type == typeof(ReconcileAgenda)),
            Arg.Any<ProtectedDecisionReadRequiresProtectedCommand>(), out Arg.Any<CommandResult?>());
        await scenario.ShouldNotHaveAppendedEvents();
    }

    [Theory]
    [InlineData(ReadProtectionMode.Off)]
    [InlineData(ReadProtectionMode.Measure)]
    public async Task should_reject_an_empty_selection_before_the_date_or_protection_checks(ReadProtectionMode maximumMode)
    {
        await using var scenario = new CommandScenario<ReconcileAgenda>();
        var workspace = GivenWorkspace(scenario, maximumMode);

        var result = await scenario.Execute(new(workspace, [], [], _due), TestContext.Current.CancellationToken);

        result.ShouldBeRejected();
        result.ShouldNotHaveExceptions();
        result.ValidationResults.ShouldContain(error =>
            error.Reason == ValidationResultReason.Rule && error.Members.SequenceEqual(["reminders", "timers"]));
        await scenario.ShouldNotHaveAppendedEvents();
    }

    static WorkspaceId GivenWorkspace(CommandScenario<ReconcileAgenda> scenario, ReadProtectionMode maximumMode)
    {
        scenario.Clock(_due.AddDays(1));
        scenario.Services.AddSingleton<IConfiguration>(new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["ReadProtection:MaximumMode"] = maximumMode.ToString() }).Build());
        var workspace = WorkspaceId.New();
        scenario.Given.ForEventSource(workspace).Events(new WorkspaceCreated(new("Personal"), false));
        return workspace;
    }
}
