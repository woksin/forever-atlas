using System.Reactive.Linq;
using ForeverAtlas.Agenda.Reminders;
using ForeverAtlas.Agenda.Reminders.Listing;
using ForeverAtlas.Market.Selling.Outcomes;
using ForeverAtlas.Notifications.AlertHistory.Listing;
using ForeverAtlas.Today;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Notifications.AlertDelivery.Missed;

[ReadModel]
public record MissedReminder(ReminderId Id, string Text, DateTimeOffset DueAt)
{
    public static ISubject<IEnumerable<MissedReminder>> MissedRemindersForVisit(
        WorkspaceId workspaceId, VisitTimestamp? previousVisit, VisitTimestamp? currentVisit, IReadModels models)
    {
        if (!AuctionOutcomePeriod.TryVisitTime(previousVisit?.Value, out var from) ||
            !AuctionOutcomePeriod.TryVisitTime(currentVisit?.Value, out var to) || from >= to)
        {
            return new BehaviorSubject<IEnumerable<MissedReminder>>([]);
        }

        return Observable.CombineLatest(
            Reminder.RemindersInWorkspace(workspaceId, models),
            FiredAlert.AlertsInWorkspace(workspaceId, models, kind: "agenda"),
            (reminders, fired) => VisitReminderGap.Calculate(reminders, fired, from, to).AsEnumerable()).AsLiveQuery();
    }
}

internal static class VisitReminderGap
{
    internal static MissedReminder[] Calculate(IEnumerable<Reminder> reminders, IEnumerable<FiredAlert> fired, DateTimeOffset from, DateTimeOffset to)
    {
        var shown = fired.Select(alert => alert.Key.Value).ToHashSet(StringComparer.Ordinal);
        return [.. reminders.Select(reminder => new
            {
                Reminder = reminder,
                DueAt = reminder.SnoozedUntil > reminder.DueAt ? reminder.SnoozedUntil.Value : reminder.DueAt
            })
            .Where(row => row.DueAt > from && row.DueAt <= to && row.Reminder.CreatedAt <= to &&
                !(row.Reminder.CompletedAt < row.DueAt) && !shown.Contains(OccurrenceKey(row.Reminder.Id, row.DueAt)))
            .OrderByDescending(row => row.DueAt).ThenBy(row => row.Reminder.Id.Value)
            .Select(row => new MissedReminder(row.Reminder.Id, row.Reminder.Text, row.DueAt))];
    }

    // Match the browser candidate's Agenda key and millisecond occurrence, including its effective snoozed due date.
    static string OccurrenceKey(ReminderId id, DateTimeOffset dueAt) =>
        FormattableString.Invariant($"reminder:{id.Value:D}@{dueAt.ToUnixTimeMilliseconds()}");
}
