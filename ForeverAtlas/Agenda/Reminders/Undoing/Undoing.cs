using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Agenda.Reminders.Undoing;

/// <summary>
/// The player undid creating a reminder (ADR 0202). The reminder leaves the Agenda; the events that created it stay
/// in history. Only the undo of a recent change appends this.
/// </summary>
[OwnedBy(EventOwnership.ViaSource)]
[EventType("reminder-creation-undone")]
public record ReminderCreationUndone;

/// <summary>
/// The player undid a snooze, a close or a done/skipped occurrence of a reminder (ADR 0202). The reminder is open
/// again with the due time and snooze it had before that change. Only the undo of a recent change appends this.
/// </summary>
/// <param name="DueAt">The due time before the undone change.</param>
/// <param name="SnoozedUntil">The snooze before the undone change, if any.</param>
[OwnedBy(EventOwnership.ViaSource)]
[EventType("reminder-change-undone")]
public record ReminderChangeUndone(DateTimeOffset DueAt, DateTimeOffset? SnoozedUntil);
