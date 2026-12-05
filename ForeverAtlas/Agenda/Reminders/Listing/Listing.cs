using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Reminders.Completing;
using ForeverAtlas.Agenda.Reminders.Creating;
using ForeverAtlas.Agenda.Reminders.Snoozing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Agenda.Reminders.Listing;

/// <summary>
/// A reminder the player set. It is due at the later of its due time and its snooze time; whether that has
/// passed is decided against the clock where it is shown.
/// </summary>
[ReadModel]
public record Reminder(
    ReminderId Id,
    WorkspaceId WorkspaceId,
    CharacterId? CharacterId,
    string Text,
    DateTimeOffset DueAt,
    DateTimeOffset CreatedAt,
    DateTimeOffset? SnoozedUntil = null,
    DateTimeOffset? CompletedAt = null)
{
    public static Reminder? Reduce(WorkspaceItemRemoved removed, Reminder? current) => null;

    public static ISubject<IEnumerable<Reminder>> RemindersInWorkspace(WorkspaceId workspaceId, IReadModels rm) =>
        rm.Observe<Reminder>(reminder => reminder.WorkspaceId == workspaceId);

    public static Reminder Reduce(ReminderCreated created, Reminder? current, EventContext context) =>
        current ?? new(
            new ReminderId(Guid.Parse(context.EventSourceId.Value)),
            created.WorkspaceId,
            created.CharacterId,
            created.Text,
            created.DueAt,
            context.Occurred);

    public static Reminder? Reduce(ReminderSnoozed snoozed, Reminder? current) =>
        current is { CompletedAt: null } ? current with { SnoozedUntil = snoozed.Until } : current;

    public static Reminder? Reduce(ReminderCompleted completed, Reminder? current, EventContext context) =>
        current is { CompletedAt: null } ? current with { CompletedAt = context.Occurred } : current;
}
