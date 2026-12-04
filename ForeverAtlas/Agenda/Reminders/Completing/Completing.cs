using Cratis.Monads;
using ForeverAtlas.Agenda.Reminders.Listing;

namespace ForeverAtlas.Agenda.Reminders.Completing;

[Command]
public record CompleteReminder(ReminderId ReminderId)
{
    public Result<ReminderCompleted, ValidationResult> Handle(Reminder? reminder) =>
        reminder is { CompletedAt: null }
            ? new ReminderCompleted()
            : ValidationResult.Error("Only an open reminder can be completed.", [nameof(ReminderId)]);
}

/// <summary>
/// The player marked a reminder as done. This is the player's word, not an observed in-game completion.
/// </summary>
[EventType("reminder-completed")]
public record ReminderCompleted;
