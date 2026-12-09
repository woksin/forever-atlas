using System.Diagnostics.CodeAnalysis;
using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using Cratis.Arc.Validation;
using Cratis.Monads;
using FluentValidation;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Reminders.Completing;
using ForeverAtlas.Agenda.Reminders.Listing;
using ForeverAtlas.Agenda.Reminders.Reassigning;
using ForeverAtlas.Agenda.Reminders.Snoozing;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes.BulkEditing;
using ForeverAtlas.Workspaces.Changes.UndoingGroup;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Agenda.Reminders.BulkEditing;

/// <summary>What one bulk edit does to every selected reminder.</summary>
public enum ReminderBulkEditAction
{
    Close = 1,
    Snooze = 2,
    Character = 3
}

/// <summary>One selected reminder of a bulk edit.</summary>
/// <param name="Id">The reminder.</param>
/// <param name="Until">When a snoozed reminder is due again; required when snoozing.</param>
/// <param name="OccurrenceDueAt">The occurrence of a repeating reminder the player saw.</param>
public record ReminderBulkRow(ReminderId Id, DateTimeOffset? Until = null, DateTimeOffset? OccurrenceDueAt = null);

/// <summary>
/// Closes, snoozes or reassigns the selected reminders as one undoable action. Every row is decided first; the reminder
/// facts are then appended together, each on its reminder's stream, followed by the marker that makes them one group.
/// </summary>
[Command]
public record ApplyReminderBulkEdit(
    WorkspaceId WorkspaceId,
    ReminderBulkEditAction Action,
    IEnumerable<ReminderBulkRow>? Reminders,
    CharacterId? CharacterId = null) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public async Task<Result<IEnumerable<EventForEventSourceId>, ValidationResult>> Handle(
        WorkspaceContents? workspace, TimeProvider clock, ICommandPipeline pipeline, CancellationToken cancellationToken)
    {
        if (workspace is not { IsDeleted: false }) return Missing("Workspace");

        ReminderBulkRow[] rows = [.. Reminders ?? []];
        var reads = new ReminderBulkEditDependencies(pipeline, cancellationToken);
        var assign = Action == ReminderBulkEditAction.Character;
        if (assign && CharacterId is not null && await Member(CharacterId, workspace, reads) is null) return Missing("Character");

        var now = clock.GetUtcNow();
        List<EventForEventSourceId> events = [];
        foreach (var row in rows)
        {
            var reminder = await reads.ReminderAt(row.Id);
            if (reminder is not { CompletedAt: null } || reminder.WorkspaceId != WorkspaceId ||
                (reminder.CharacterId is { } owner && await Member(owner, workspace, reads) is null)) return Missing("Reminder");
            if (Decide(row, reminder, now, out var change) is { } problem) return problem;
            if (change is not null) events.Add(new(reminder.Id, change));
        }

        return Record(events);
    }

    // A row that already is as asked leaves no fact.
    ValidationResult? Decide(ReminderBulkRow row, Reminder reminder, DateTimeOffset now, out object? change)
    {
        change = null;
        if (Action == ReminderBulkEditAction.Character)
        {
            if (reminder.CharacterId != CharacterId) change = new ReminderCharacterChanged(CharacterId);
            return null;
        }

        if (Action == ReminderBulkEditAction.Close)
        {
            change = new ReminderCompleted();
            return null;
        }

        var decision = new SnoozeReminder(reminder.Id, row.Until!.Value, row.OccurrenceDueAt).Decide(reminder, now);
        if (decision.TryGetError(out var problem)) return problem;
        if (decision.TryGetResult(out var snoozed) && reminder.SnoozedUntil != snoozed.Until) change = snoozed;
        return null;
    }

    // The facts are on the reminders' own streams; the marker on the workspace stream names them.
    Result<IEnumerable<EventForEventSourceId>, ValidationResult> Record(List<EventForEventSourceId> events)
    {
        if (events.Count == 0) return Result<IEnumerable<EventForEventSourceId>, ValidationResult>.Success([]);
        if (events.Count > UndoChanges.MaximumChanges) return InvalidSelection();

        var group = Guid.NewGuid();
        var streams = events.Select(entry => Guid.Parse(entry.EventSourceId.Value)).Where(id => id != WorkspaceId.Value).Distinct().ToArray();
        return Result<IEnumerable<EventForEventSourceId>, ValidationResult>.Success(
        [
            .. events.Select(entry => entry with { Tags = [BulkEditRecorded.TagFor(group)] }),
            new(WorkspaceId, new BulkEditRecorded(group, events.Count, streams))
        ]);
    }

    async Task<CharacterDetail?> Member(CharacterId id, WorkspaceContents workspace, ReminderBulkEditDependencies reads) =>
        workspace.CharacterIds.Contains(id.Value) && await reads.CharacterAt(id) is { RetiredAt: null } character &&
        character.WorkspaceId == WorkspaceId ? character : null;

    static ValidationResult InvalidSelection() => ValidationResult.Error("Choose a valid bulk edit of up to 25 changes.", [nameof(Action)]);

    static ValidationResult Missing(string type) => ValidationResult.Error($"{type} not found in this workspace.", [nameof(WorkspaceId)]);
}

public class ApplyReminderBulkEditValidator : CommandValidator<ApplyReminderBulkEdit>
{
    public ApplyReminderBulkEditValidator()
    {
        RuleFor(command => command.Action).Must((command, action) => IsValidSelection(action, command.Reminders))
            .WithMessage("Choose a valid bulk edit of up to 25 changes.");
    }

    static bool IsValidSelection(ReminderBulkEditAction action, IEnumerable<ReminderBulkRow>? reminders)
    {
        ReminderBulkRow[] rows = [.. reminders ?? []];
        return Enum.IsDefined(action) && rows.Length is > 0 and <= UndoChanges.MaximumChanges &&
            rows.All(row => row?.Id is not null && row.Id.Value != Guid.Empty &&
                (action != ReminderBulkEditAction.Snooze || row.Until is not null)) &&
            rows.DistinctBy(row => row.Id.Value).Count() == rows.Length;
    }
}

/// <summary>Reads each selected dependency when needed in the bulk edit's protected command unit.</summary>
/// <param name="pipeline">The command pipeline the reads run in.</param>
/// <param name="cancellationToken">The cancellation of the command.</param>
internal sealed class ReminderBulkEditDependencies(ICommandPipeline pipeline, CancellationToken cancellationToken)
{
    internal Task<Reminder?> ReminderAt(ReminderId source) => Read<Reminder>(new ReadReminderBulkEditReminder(source));

    internal Task<CharacterDetail?> CharacterAt(CharacterId source) => Read<CharacterDetail>(new ReadReminderBulkEditCharacter(source));

    // The parent and each child resolve their own effective read-protection mode.
    internal static void RequireProtection()
    {
        if (CommandDecisionPolicy.ReadProtection != ReadProtectionMode.On)
        {
            throw new ProtectedDecisionReadRequiresProtectedCommand();
        }
    }

    async Task<T?> Read<T>(object command) where T : class
    {
        RequireProtection();
        var read = await pipeline.Execute<ReminderBulkEditSnapshot<T>>(command, cancellationToken);
        if (!read.IsSuccess)
            throw new ReminderBulkEditDependencyReadFailed(read);

        var snapshot = read.Response ?? throw new ReminderBulkEditDependencyReadFailed(
            CommandResult.Error(read.CorrelationId, "The bulk edit dependency read did not return a snapshot."));
        return snapshot.Value;
    }
}

// A successful protected read can find no row; a missing envelope is a pipeline failure.
internal sealed record ReminderBulkEditSnapshot<T>(T? Value) where T : class;

[Command, ProtocolOnly]
internal sealed record ReadReminderBulkEditReminder(ReminderId ReminderSource)
{
    public ReminderBulkEditSnapshot<Reminder> Handle([LookUpBy(nameof(ReminderSource))] Reminder? reminder)
    {
        ReminderBulkEditDependencies.RequireProtection();
        return new(reminder);
    }
}

[Command, ProtocolOnly]
internal sealed record ReadReminderBulkEditCharacter(CharacterId CharacterSource)
{
    public ReminderBulkEditSnapshot<CharacterDetail> Handle([LookUpBy(nameof(CharacterSource))] CharacterDetail? character)
    {
        ReminderBulkEditDependencies.RequireProtection();
        return new(character);
    }
}

internal sealed class ReminderBulkEditDependencyReadFailed(CommandResult result) : Exception("The bulk edit dependency read failed.")
{
    public CommandResult Result { get; } = result;
}

internal sealed class ReminderBulkEditDependencyReadFailureMapper : ICommandExceptionMapper
{
    public bool TryMap(CommandContext context, Exception exception, [NotNullWhen(true)] out CommandResult? result)
    {
        result = (exception as ReminderBulkEditDependencyReadFailed)?.Result;
        return result is not null;
    }
}
