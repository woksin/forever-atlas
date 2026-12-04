using Cratis.Monads;
using ForeverAtlas.Agenda.Reminders.Listing;

namespace ForeverAtlas.Agenda.Reminders.Snoozing;

[Command]
public record SnoozeReminder(ReminderId ReminderId, DateTimeOffset Until)
{
    public Result<ReminderSnoozed, ValidationResult> Handle(Reminder? reminder, TimeProvider clock) =>
        reminder is not { CompletedAt: null }
            ? ValidationResult.Error("Only an open reminder can be snoozed.", [nameof(ReminderId)])
            : Until <= clock.GetUtcNow()
                ? ValidationResult.Error("Snooze until a later moment.", [nameof(Until)])
                : new ReminderSnoozed(Until);
}

[EventType("reminder-snoozed")]
public record ReminderSnoozed(DateTimeOffset Until);
