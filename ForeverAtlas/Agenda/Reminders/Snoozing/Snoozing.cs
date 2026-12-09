using Cratis.Monads;
using ForeverAtlas.Agenda.Reminders.Listing;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Agenda.Reminders.Snoozing;

[Command]
public record SnoozeReminder(ReminderId ReminderId, DateTimeOffset Until, DateTimeOffset? OccurrenceDueAt = null)
{
    public Result<ReminderSnoozed, ValidationResult> Handle(
        Reminder? reminder,
        [LookUpBy(nameof(reminder), nameof(Reminder.WorkspaceId))] WorkspaceContents? workspace,
        [LookUpBy(nameof(reminder), nameof(Reminder.CharacterId))] CharacterDirectoryEntry? character,
        TimeProvider clock) =>
        reminder is { CompletedAt: null } && ReminderOwner.CanAct(reminder, workspace, character)
            ? Decide(reminder, clock.GetUtcNow())
            : ValidationResult.Error("Only an open reminder can be snoozed.", [nameof(ReminderId)]);

    internal Result<ReminderSnoozed, ValidationResult> Decide(Reminder reminder, DateTimeOffset now)
    {
        if (Until <= now) return ValidationResult.Error("Snooze until a later moment.", [nameof(Until)]);
        if (reminder.Recurrence is null) return new ReminderSnoozed(Until);
        if (!reminder.MatchesOccurrence(OccurrenceDueAt))
            return ValidationResult.Error("The reminder occurrence has already changed.", [nameof(OccurrenceDueAt)]);
        if (Until <= reminder.DueAt)
            return ValidationResult.Error("Snooze until a later moment.", [nameof(Until)]);

        return new ReminderSnoozed(Until, reminder.DueAt);
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("reminder-snoozed")]
public record ReminderSnoozed(DateTimeOffset Until, DateTimeOffset? OccurrenceDueAt = null);
