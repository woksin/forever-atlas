using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Reminders.Creating;
using ForeverAtlas.Agenda.Reminders.Creating.Demo;
using ForeverAtlas.Agenda.Reminders;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;

namespace ForeverAtlas.Specs.Agenda.Reminders.Creating.Demo.for_ReminderDemoSeed;

public class when_seeding_the_demo : a_demo_seed_context
{
    EventForEventSourceId[] _events = [];

    async Task Because() => _events = [.. await new ReminderDemoSeed().Seed(context)];

    [Fact] public void should_sit_at_todays_position() => new ReminderDemoSeed().Position.ShouldEqual(200);

    [Fact] public void should_create_the_sample_reminder_for_the_tailor_fifteen_minutes_ago() =>
        _events.Select(entry => (ReminderCreated)entry.Event).ShouldEqual(new[]
        {
            new ReminderCreated(context.Workspace, context.Character(DemoAccountFixture.Aster), "Sample: check expedition supplies", anchor.AddMinutes(-15))
        });

    [Fact] public void should_derive_the_reminder_id_from_the_workspace() =>
        _events.Select(entry => entry.EventSourceId.ToString()).ShouldEqual(
            new[] { new ReminderId(context.IdFor("reminder", "check-expedition-supplies")).ToString() });
}
