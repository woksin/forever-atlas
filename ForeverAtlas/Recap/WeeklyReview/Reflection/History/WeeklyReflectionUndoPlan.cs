using Cratis.Chronicle.EventSequences;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Undoing;

namespace ForeverAtlas.Recap.WeeklyReview.Reflection.History;

/// <summary>
/// The undo of weekly reflection changes for one command. The history and the reflections are read once, through protected reads,
/// and every undone member folds its compensation into both, so a later member is decided against what the earlier ones leave.
/// </summary>
/// <param name="context">What the command has at hand.</param>
sealed class WeeklyReflectionUndoPlan(RecentChangeUndoContext context) : IRecentChangeUndo
{
    // Ids the simulated entries take; real sequence numbers stay far below them.
    const long SimulatedBase = long.MaxValue / 2;

    WeeklyReflectionHistory? _history;
    WeeklyReflectionBook? _reflections;
    bool _historyRead;
    bool _reflectionsRead;
    long _simulated = SimulatedBase;
    DateTimeOffset _now;

    bool IsWorkspace(ChangeStreamId stream) => stream.Value == context.WorkspaceId.Value;

    /// <inheritdoc/>
    public async Task<IEnumerable<ContributedChange>> Changes(IReadOnlyCollection<ChangeStreamId> streams) =>
        streams.Any(IsWorkspace) && await History() is { } history ? history.ToChanges() : [];

    /// <inheritdoc/>
    public async Task<(IEnumerable<EventForEventSourceId> Events, RecentChangeRefusal? Refusal)> Decide(ChangeStreamId stream, long changeId, DateTimeOffset now)
    {
        _now = now;
        if (!IsWorkspace(stream) || await History() is not { } history || history.Find(changeId) is not { } entry)
            return ([], Refused(UndoProblem.StateChanged));

        var (compensation, problem) = WeeklyReflectionUndo.Decide(context.Workspace, entry, await Reflections());
        return compensation is null
            ? ([], Refused(problem!))
            : ([new EventForEventSourceId(context.WorkspaceId, compensation)], null);
    }

    /// <inheritdoc/>
    public void Applied(ChangeStreamId stream, long changeId, IEnumerable<EventForEventSourceId> events)
    {
        if (_history is null || !IsWorkspace(stream)) return;

        foreach (var appended in events)
        {
            _history = _history.After(appended.Event, ++_simulated, _now);
            if (appended.Event is WeeklyReflectionSaved saved) _reflections = WeeklyReflectionBook.Reduce(saved, _reflections, EventContext.EmptyWithEventSourceId(context.WorkspaceId));
        }

        // The marker of the undo follows its compensation.
        _history = _history.Undo(changeId, _simulated + 1);
        _simulated++;
    }

    static RecentChangeRefusal Refused(UndoProblem problem) => new(problem.Message, problem.Code);

    async Task<WeeklyReflectionHistory?> History()
    {
        if (!_historyRead)
        {
            _history = await context.ReadProtected<WeeklyReflectionHistory>(
                context.WorkspaceId.Value, new ReadUndoWeeklyReflectionHistory(context.WorkspaceId));
            _historyRead = true;
        }

        return _history;
    }

    async Task<WeeklyReflectionBook?> Reflections()
    {
        if (!_reflectionsRead)
        {
            _reflections = await context.ReadProtected<WeeklyReflectionBook>(
                context.WorkspaceId.Value, new ReadUndoWeeklyReflectionBook(context.WorkspaceId));
            _reflectionsRead = true;
        }

        return _reflections;
    }
}
