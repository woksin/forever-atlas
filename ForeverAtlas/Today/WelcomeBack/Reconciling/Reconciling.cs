using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.ReadModels;
using Cratis.Monads;
using ForeverAtlas.Agenda.Reminders;
using ForeverAtlas.Agenda.Reminders.Advancing;
using ForeverAtlas.Agenda.Reminders.Completing;
using ForeverAtlas.Agenda.Reminders.Listing;
using ForeverAtlas.Agenda.Reminders.Snoozing;
using ForeverAtlas.Agenda.Timers;
using ForeverAtlas.Agenda.Timers.Listing;
using ForeverAtlas.Agenda.Timers.Removing;
using ForeverAtlas.Agenda.Timers.Setting;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes.BulkEditing;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Today.WelcomeBack.Reconciling;

public record ReturnReminderSelection(Guid Id, DateTimeOffset ExpectedDueAt, DateTimeOffset? OccurrenceDueAt);
public record ReturnTimerSelection(Guid Id, DateTimeOffset ReadyAt, DateTimeOffset RecordedAt);

/// <summary>Applies one selected return step as a single, undoable bulk edit.</summary>
[Command]
public record ReconcileAgenda(WorkspaceId WorkspaceId, ReturnReminderSelection[]? Reminders, ReturnTimerSelection[]? Timers,
    DateTimeOffset? RedateTo) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public async Task<Result<IEnumerable<EventForEventSourceId>, ValidationResult>> Handle(WorkspaceContents? workspace,
        IDecisionReads reads, TimeProvider clock)
    {
        if (workspace is not { IsDeleted: false, IsDemo: false }) return Missing("Workspace");
        var events = new List<EventForEventSourceId>();
        var reminders = Reminders ?? [];
        var timers = Timers ?? [];
        var now = clock.GetUtcNow();
        if (reminders.Any(row => row is null) || timers.Any(row => row is null) ||
            !ApplyBulkEdit.ValidIds([.. reminders.Select(row => row.Id), .. timers.Select(row => row.Id)]))
            return ValidationResult.Error("Choose a valid bulk edit of up to 25 changes.", [nameof(Reminders), nameof(Timers)]);
        if (RedateTo is { } date && date <= now)
            return ValidationResult.Error("Choose a future date and time.", [nameof(RedateTo)]);

        foreach (var row in reminders)
        {
            var result = await ReconcileReminder(row, workspace, reads, now);
            if (result.TryGetError(out var problem)) return problem;
            if (result.TryGetResult(out var change)) events.Add(change);
        }
        foreach (var row in timers)
        {
            var result = await ReconcileTimer(row, workspace, reads, now);
            if (result.TryGetError(out var problem)) return problem;
            if (result.TryGetResult(out var change)) events.Add(change);
        }
        return ApplyBulkEdit.Record(WorkspaceId, events);
    }

    async Task<Result<EventForEventSourceId, ValidationResult>> ReconcileReminder(ReturnReminderSelection row,
        WorkspaceContents workspace, IDecisionReads reads, DateTimeOffset now)
    {
        var reminder = (await reads.Get<Reminder>(row.Id)).Instance;
        if (reminder is not { CompletedAt: null } || reminder.WorkspaceId != WorkspaceId) return Missing("Reminder");
        var owner = reminder.CharacterId is { } character
            ? (await reads.Get<CharacterDirectoryEntry>(character.Value)).Instance : null;
        if (!ReminderOwner.CanAct(reminder, workspace, owner)) return Missing("Reminder");
        var due = reminder.SnoozedUntil ?? reminder.DueAt;
        if (due > now || !SameInstant(row.ExpectedDueAt, due) ||
            (reminder.Recurrence is not null && !reminder.MatchesOccurrence(row.OccurrenceDueAt))) return AgendaChanged();

        if (RedateTo is { } date)
            return ForStream(reminder.Id, new SnoozeReminder(reminder.Id, date, row.OccurrenceDueAt).Decide(reminder, now));
        if (reminder.Recurrence is { } rule)
            return ForStream(reminder.Id, new AdvanceReminder(reminder.Id, row.OccurrenceDueAt!.Value, true).Decide(reminder, rule, now));
        return ForStream(reminder.Id, new CompleteReminder(reminder.Id).Handle(reminder, workspace, owner));
    }

    async Task<Result<EventForEventSourceId, ValidationResult>> ReconcileTimer(ReturnTimerSelection row,
        WorkspaceContents workspace, IDecisionReads reads, DateTimeOffset now)
    {
        var timer = (await reads.Get<CharacterTimer>(row.Id)).Instance;
        if (timer is not { IsRemoved: false, Source: TimerSource.Manual, SharedGroup: null } || timer.WorkspaceId != WorkspaceId ||
            await Member(timer.CharacterId.Value, workspace, reads) is null) return Missing("Editable timer");
        if (timer.ReadyAt is not { } ready || ready > now || !SameInstant(row.ReadyAt, ready) ||
            !SameInstant(row.RecordedAt, timer.RecordedAt)) return AgendaChanged();

        return RedateTo is null ? ForStream(timer.Id, new RemoveCharacterTimer(timer.Id).Handle(timer)) :
            ForStream(timer.Id, new SetCharacterTimer(WorkspaceId, timer.CharacterId, timer.Kind, timer.Label, timer.SharedGroup, RedateTo).Handle(workspace));
    }

    static Result<EventForEventSourceId, ValidationResult> ForStream<T>(EventSourceId stream, Result<T, ValidationResult> decision) where T : class
    {
        if (decision.TryGetResult(out var change)) return new EventForEventSourceId(stream, change);
        decision.TryGetError(out var problem);
        return problem!;
    }

    async Task<CharacterDetail?> Member(Guid id, WorkspaceContents workspace, IDecisionReads reads) =>
        workspace.CharacterIds.Contains(id) && (await reads.Get<CharacterDetail>(id)).Instance is { RetiredAt: null } character &&
        character.WorkspaceId == WorkspaceId ? character : null;

    static ValidationResult Missing(string type) => ValidationResult.Error($"{type} not found in this workspace.", [nameof(WorkspaceId)]);

    static bool SameInstant(DateTimeOffset? displayed, DateTimeOffset recorded) => displayed?.ToUnixTimeMilliseconds() == recorded.ToUnixTimeMilliseconds();

    static ValidationResult AgendaChanged() => ValidationResult.Error("An agenda entry changed. Review the current list before trying again.", [nameof(Reminders), nameof(Timers)]);
}
