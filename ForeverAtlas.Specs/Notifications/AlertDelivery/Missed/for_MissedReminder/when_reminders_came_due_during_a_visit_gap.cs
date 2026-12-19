using ForeverAtlas.Agenda.Reminders;
using ForeverAtlas.Agenda.Reminders.Listing;
using ForeverAtlas.Notifications.AlertDelivery.Missed;
using ForeverAtlas.Notifications.AlertHistory;
using ForeverAtlas.Notifications.AlertHistory.Listing;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Notifications.AlertDelivery.Missed.for_MissedReminder;

public class when_reminders_came_due_during_a_visit_gap
{
    [Theory]
    [InlineData(false, false, true)]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    public void should_only_list_a_reminder_if_its_effective_due_time_is_in_the_gap_and_it_was_not_shown(bool shown, bool dueAfterVisit, bool missed)
    {
        var workspace = WorkspaceId.New();
        var previousVisit = DateTimeOffset.UnixEpoch.AddDays(2);
        var currentVisit = previousVisit.AddDays(1);
        var due = dueAfterVisit ? currentVisit.AddMinutes(1) : previousVisit.AddHours(1);
        var reminder = new Reminder(ReminderId.New(), workspace, null, "Reminder", previousVisit.AddHours(-1),
            previousVisit.AddDays(-1), SnoozedUntil: due);
        var key = new AlertKey(FormattableString.Invariant($"reminder:{reminder.Id.Value:D}@{due.ToUnixTimeMilliseconds()}"));
        FiredAlert[] fired = shown ? [new(AlertId.For(workspace, "agenda", key), workspace, key, "agenda", "Reminder due", reminder.Text, null, due)] : [];

        VisitReminderGap.Calculate([reminder], fired, previousVisit, currentVisit).Select(row => row.Id)
            .ShouldEqual(missed ? [reminder.Id] : []);
    }
}
