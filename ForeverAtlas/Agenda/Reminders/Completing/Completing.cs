using Cratis.Monads;
using ForeverAtlas.Agenda.Reminders.Listing;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Agenda.Reminders.Completing;

[Command]
public record CompleteReminder(ReminderId ReminderId)
{
    public Result<ReminderCompleted, ValidationResult> Handle(
        Reminder? reminder,
        [LookUpBy(nameof(reminder), nameof(Reminder.WorkspaceId))] WorkspaceContents? workspace,
        [LookUpBy(nameof(reminder), nameof(Reminder.CharacterId))] CharacterDirectoryEntry? character) =>
        reminder is { CompletedAt: null } && ReminderOwner.CanAct(reminder, workspace, character)
            ? new ReminderCompleted()
            : ValidationResult.Error("Only an open reminder can be completed.", [nameof(ReminderId)]);
}

/// <summary>
/// The player closed a reminder: done for a one-off, or stopped for a series. This is not an observed in-game completion.
/// </summary>
[OwnedBy(EventOwnership.ViaSource)]
[EventType("reminder-completed")]
public record ReminderCompleted;
