using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Reminders.Advancing;
using ForeverAtlas.Agenda.Reminders.Completing;
using ForeverAtlas.Agenda.Reminders.Creating;
using ForeverAtlas.Agenda.Reminders.Recurring;
using ForeverAtlas.Agenda.Reminders.Snoozing;
using ForeverAtlas.Agenda.Reminders.Undoing;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

using ForeverAtlas.Agenda.Reminders.Reassigning;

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
    DateTimeOffset? CompletedAt = null,
    ReminderRecurrence? Recurrence = null)
{
    // Browser dates have millisecond precision; events still carry the exact saved instant for replay.
    internal bool MatchesOccurrence(DateTimeOffset? occurrence) => occurrence?.ToUnixTimeMilliseconds() == DueAt.ToUnixTimeMilliseconds();

    public static Reminder? Reduce(WorkspaceItemRemoved removed, Reminder? current) => null;
    public static Reminder? Reduce(ReminderRemovedWithWorkspace removed, Reminder? current) => null;

    public static ISubject<IEnumerable<Reminder>> RemindersInWorkspace(WorkspaceId workspaceId, IReadModels rm) =>
        Observable.CombineLatest(
            rm.Observe<Reminder>(reminder => reminder.WorkspaceId == workspaceId),
            rm.Observe<CharacterDirectoryEntry>(character => character.WorkspaceId == workspaceId && character.RetiredAt == null),
            VisibleReminders).AsLiveQuery();

    static IEnumerable<Reminder> VisibleReminders(IEnumerable<Reminder> reminders, IEnumerable<CharacterDirectoryEntry> characters)
    {
        var active = characters.Select(character => character.Id).ToHashSet();
        return reminders.Where(reminder => reminder.CharacterId is null || active.Contains(reminder.CharacterId)).ToArray();
    }

    public static Reminder Reduce(ReminderCreated created, Reminder? current, EventContext context) =>
        current ?? new(
            new ReminderId(Guid.Parse(context.EventSourceId.Value)),
            created.WorkspaceId,
            created.CharacterId,
            created.Text,
            created.DueAt,
            context.Occurred);

    public static Reminder Reduce(RecurringReminderCreated created, Reminder? current, EventContext context) =>
        current ?? new(
            new ReminderId(Guid.Parse(context.EventSourceId.Value)),
            created.WorkspaceId,
            created.CharacterId,
            created.Text,
            created.DueAt,
            context.Occurred,
            Recurrence: created.Recurrence);

    public static Reminder? Reduce(ReminderSnoozed snoozed, Reminder? current) =>
        current is { CompletedAt: null } && (current.Recurrence is null || current.DueAt == snoozed.OccurrenceDueAt)
            ? current with { SnoozedUntil = snoozed.Until }
            : current;

    public static Reminder? Reduce(ReminderOccurrenceAdvanced advanced, Reminder? current) =>
        current is { CompletedAt: null, Recurrence: not null } && current.DueAt == advanced.DueAt && advanced.NextDueAt > current.DueAt
            ? current with { DueAt = advanced.NextDueAt, SnoozedUntil = null }
            : current;

    public static Reminder? Reduce(ReminderCompleted completed, Reminder? current, EventContext context) =>
        current is { CompletedAt: null } ? current with { CompletedAt = context.Occurred } : current;

    public static Reminder? Reduce(ReminderCharacterChanged changed, Reminder? current) =>
        current is { CompletedAt: null } ? current with { CharacterId = changed.CharacterId } : current;

    // Undo of a recent change (ADR 0202): the reminder is gone, or open again as it was before the undone change.
    public static Reminder? Reduce(ReminderCreationUndone undone, Reminder? current) => null;

    public static Reminder? Reduce(ReminderChangeUndone undone, Reminder? current) =>
        current is null ? null : current with { DueAt = undone.DueAt, SnoozedUntil = undone.SnoozedUntil, CompletedAt = null };
}
