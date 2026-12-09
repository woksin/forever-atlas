using Cratis.Chronicle.EventSequences;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Undoing;

namespace ForeverAtlas.Agenda.Reminders.History;

/// <summary>
/// The undo of reminder changes for one command. Each reminder's history is read once, through a protected read, and
/// every undone member folds its compensation into it, so a later member is decided against what the earlier ones leave.
/// </summary>
/// <param name="context">What the command has at hand.</param>
sealed class ReminderUndoPlan(RecentChangeUndoContext context) : IRecentChangeUndo
{
    // Ids the simulated entries take; real sequence numbers stay far below them.
    const long SimulatedBase = long.MaxValue / 2;

    readonly Dictionary<Guid, ReminderHistory?> _histories = [];
    long _simulated = SimulatedBase;
    DateTimeOffset _now;

    /// <inheritdoc/>
    public async Task<IEnumerable<ContributedChange>> Changes(IReadOnlyCollection<ChangeStreamId> streams)
    {
        List<ContributedChange> changes = [];
        foreach (var stream in streams)
        {
            if (await History(stream) is { } history) changes.AddRange(history.ToChanges());
        }

        return changes;
    }

    /// <inheritdoc/>
    public async Task<(IEnumerable<EventForEventSourceId> Events, RecentChangeRefusal? Refusal)> Decide(ChangeStreamId stream, long changeId, DateTimeOffset now)
    {
        _now = now;
        if (await History(stream) is not { } history || history.Find(changeId) is not { } entry)
            return ([], new(UndoProblem.StateChanged.Message, UndoProblem.StateChanged.Code));

        var (compensation, problem) = await ReminderUndo.Decide(
            entry.Change, entry.Before, history.Current, context.WorkspaceId, context.Workspace, context.Character);
        return compensation is null
            ? ([], new(problem ?? ReminderUndo.CannotBeUndone))
            : ([new EventForEventSourceId(stream, compensation)], null);
    }

    /// <inheritdoc/>
    public void Applied(ChangeStreamId stream, long changeId, IEnumerable<EventForEventSourceId> events)
    {
        if (!_histories.TryGetValue(stream.Value, out var history) || history is null) return;

        foreach (var appended in events) history = history.After(appended.Event, ++_simulated, _now);

        // The marker of the undo follows its compensation.
        _histories[stream.Value] = history.Undo(changeId, _simulated + 1);
        _simulated++;
    }

    async Task<ReminderHistory?> History(ChangeStreamId stream)
    {
        if (!_histories.TryGetValue(stream.Value, out var history))
        {
            history = await context.ReadProtected<ReminderHistory>(stream.Value, new ReadUndoReminderHistory(new ReminderId(stream.Value)));
            _histories[stream.Value] = history;
        }

        return history;
    }
}
