using Cratis.Chronicle.EventSequences;
using ForeverAtlas.Agenda.Timers.Listing;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Undoing;

namespace ForeverAtlas.Agenda.Timers.History;

/// <summary>
/// The undo of timer changes for one command. Each timer's history and state are read once, through protected reads,
/// and every undone member folds its compensation into both, so a later member is decided against what the earlier ones leave.
/// </summary>
/// <param name="context">What the command has at hand.</param>
sealed class TimerUndoPlan(RecentChangeUndoContext context) : IRecentChangeUndo
{
    readonly Dictionary<Guid, TimerHistory?> _histories = [];
    readonly Dictionary<Guid, CharacterTimer?> _timers = [];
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
            return ([], Refused(UndoProblem.StateChanged));

        var (compensation, problem) = await TimerUndo.Decide(
            entry.Before, history.Current, await Timer(stream), context.WorkspaceId, context.Workspace, context.Character);
        return compensation is null
            ? ([], Refused(problem ?? UndoProblem.StateChanged))
            : ([new EventForEventSourceId(stream, compensation)], null);
    }

    /// <inheritdoc/>
    public void Applied(ChangeStreamId stream, long changeId, IEnumerable<EventForEventSourceId> events)
    {
        if (!_histories.TryGetValue(stream.Value, out var history) || history is null) return;

        foreach (var appended in events) history = history.After(appended.Event, _now);

        // The compensation leaves no entry, so the marker only marks the change; the timer is then as the history has it.
        _histories[stream.Value] = history.Undo(changeId, long.MaxValue);
        _timers[stream.Value] = history.Current;
    }

    static RecentChangeRefusal Refused(UndoProblem problem) => new(problem.Message, problem.Code);

    async Task<TimerHistory?> History(ChangeStreamId stream)
    {
        if (!_histories.TryGetValue(stream.Value, out var history))
        {
            history = await context.ReadProtected<TimerHistory>(stream.Value, new ReadUndoTimerHistory(new TimerId(stream.Value)));
            _histories[stream.Value] = history;
        }

        return history;
    }

    async Task<CharacterTimer?> Timer(ChangeStreamId stream)
    {
        if (!_timers.TryGetValue(stream.Value, out var timer))
        {
            timer = await context.ReadProtected<CharacterTimer>(stream.Value, new ReadUndoTimerState(new TimerId(stream.Value)));
            _timers[stream.Value] = timer;
        }

        return timer;
    }
}
