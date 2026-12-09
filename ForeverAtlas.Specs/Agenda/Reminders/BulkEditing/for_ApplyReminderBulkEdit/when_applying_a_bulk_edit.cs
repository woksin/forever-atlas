using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using ForeverAtlas.Agenda.Reminders;
using ForeverAtlas.Agenda.Reminders.BulkEditing;
using ForeverAtlas.Agenda.Reminders.Completing;
using ForeverAtlas.Agenda.Reminders.Creating;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes.BulkEditing;
using ForeverAtlas.Workspaces.Workspace.Creation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ForeverAtlas.Specs.Agenda.Reminders.BulkEditing.for_ApplyReminderBulkEdit;

public class when_applying_a_bulk_edit : Specification
{
    [Fact]
    public async Task should_close_every_reminder_on_its_own_stream_and_append_the_group_marker()
    {
        await using var scenario = new CommandScenario<ApplyReminderBulkEdit>();
        var (workspace, first) = GivenReminder(scenario);
        var second = ReminderId.New();
        scenario.Given.ForEventSource(second).Events(new ReminderCreated(workspace, null, "Bank", DateTimeOffset.UnixEpoch));

        var result = await scenario.Execute(new(workspace, ReminderBulkEditAction.Close, [new(first), new(second)]), TestContext.Current.CancellationToken);

        result.ShouldBeSuccessful();
        await scenario.ShouldHaveAppendedEvent<ApplyReminderBulkEdit, ReminderCompleted>(first);
        await scenario.ShouldHaveAppendedEvent<ApplyReminderBulkEdit, ReminderCompleted>(second);
        await scenario.ShouldHaveAppendedEvent<ApplyReminderBulkEdit, BulkEditRecorded>(workspace, marker =>
            marker.ChangeCount == 2 && marker.StreamIds.Order().SequenceEqual(new[] { first.Value, second.Value }.Order()));
    }

    [Fact]
    public async Task should_refuse_the_whole_edit_when_one_reminder_is_unknown()
    {
        await using var scenario = new CommandScenario<ApplyReminderBulkEdit>();
        var (workspace, reminder) = GivenReminder(scenario);

        var result = await scenario.Execute(new(workspace, ReminderBulkEditAction.Close, [new(reminder), new(ReminderId.New())]),
            TestContext.Current.CancellationToken);

        result.ShouldBeRejected();
        await scenario.ShouldNotHaveAppendedEvents();
    }

    [Fact]
    public async Task should_refuse_a_snooze_without_a_moment()
    {
        await using var scenario = new CommandScenario<ApplyReminderBulkEdit>();
        var (workspace, reminder) = GivenReminder(scenario);

        var result = await scenario.Execute(new(workspace, ReminderBulkEditAction.Snooze, [new(reminder)]), TestContext.Current.CancellationToken);

        result.ShouldBeRejected();
        await scenario.ShouldNotHaveAppendedEvents();
    }

    static (WorkspaceId Workspace, ReminderId Reminder) GivenReminder(CommandScenario<ApplyReminderBulkEdit> scenario)
    {
        scenario.Services.AddSingleton<IConfiguration>(new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["ReadProtection:MaximumMode"] = nameof(ReadProtectionMode.On) }).Build());
        scenario.Services.AddSingleton(TimeProvider.System);
        var workspace = WorkspaceId.New();
        var reminder = ReminderId.New();
        scenario.Given.ForEventSource(workspace).Events(new WorkspaceCreated(new("Personal"), false));
        scenario.Given.ForEventSource(reminder).Events(new ReminderCreated(workspace, null, "Restock", DateTimeOffset.UnixEpoch));
        return (workspace, reminder);
    }
}
