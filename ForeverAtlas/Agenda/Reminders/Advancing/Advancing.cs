using Cratis.Monads;
using ForeverAtlas.Agenda.Reminders.Listing;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Agenda.Reminders.Advancing;

[Command]
public record AdvanceReminder(ReminderId ReminderId, DateTimeOffset OccurrenceDueAt, bool Skip)
{
    public Result<ReminderOccurrenceAdvanced, ValidationResult> Handle(
        Reminder? reminder,
        [LookUpBy(nameof(reminder), nameof(Reminder.WorkspaceId))] WorkspaceContents? workspace,
        [LookUpBy(nameof(reminder), nameof(Reminder.CharacterId))] CharacterDirectoryEntry? character,
        TimeProvider clock)
    {
        if (reminder is not { CompletedAt: null, Recurrence: { } rule } || !ReminderOwner.CanAct(reminder, workspace, character))
            return ValidationResult.Error("Only an active recurring reminder can advance.", [nameof(ReminderId)]);
        return Decide(reminder, rule, clock.GetUtcNow());
    }

    internal Result<ReminderOccurrenceAdvanced, ValidationResult> Decide(Reminder reminder, ReminderRecurrence rule, DateTimeOffset now)
    {
        if (!reminder.MatchesOccurrence(OccurrenceDueAt))
            return ValidationResult.Error("The reminder occurrence has already changed.", [nameof(OccurrenceDueAt)]);

        var after = now > reminder.DueAt ? now : reminder.DueAt;
        return ReminderSchedule.Parse(rule)?.FirstAfter(after) is { } next
            ? new ReminderOccurrenceAdvanced(reminder.DueAt, next, Skip)
            : ValidationResult.Error("No next occurrence could be computed for this reminder.", [nameof(ReminderId)]);
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("reminder-occurrence-advanced")]
public record ReminderOccurrenceAdvanced(DateTimeOffset DueAt, DateTimeOffset NextDueAt, bool Skipped);
