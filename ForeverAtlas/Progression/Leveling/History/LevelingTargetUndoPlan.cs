using Cratis.Chronicle.EventSequences;
using ForeverAtlas.Progression.Leveling.TargetClearing;
using ForeverAtlas.Progression.Leveling.TargetSetting;
using ForeverAtlas.Progression.Leveling.Targets;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Undoing;

namespace ForeverAtlas.Progression.Leveling.History;

/// <summary>
/// The undo of leveling target changes for one command. The history and the targets are read once, through protected reads,
/// and every undone member folds its compensation into both, so a later member is decided against what the earlier ones leave.
/// </summary>
/// <param name="context">What the command has at hand.</param>
sealed class LevelingTargetUndoPlan(RecentChangeUndoContext context) : IRecentChangeUndo
{
    // Ids the simulated entries take; real sequence numbers stay far below them.
    const long SimulatedBase = long.MaxValue / 2;

    LevelingTargetHistory? _history;
    LevelingTargetBook? _book;
    bool _historyRead;
    bool _bookRead;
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
        if (await History() is not { } history || history.Find(changeId) is not { } entry)
            return ([], Refused(UndoProblem.StateChanged));

        var (compensation, problem) = await LevelingTargetUndo.Decide(
            stream.Value, context.WorkspaceId, entry.ToChange(), context.Character, Book);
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
            _book = appended.Event switch
            {
                LevelingTargetSet set => LevelingTargetBook.Reduce(set, _book),
                LevelingTargetCleared cleared => LevelingTargetBook.Reduce(cleared, _book),
                _ => _book
            };
        }

        // The marker of the undo follows its compensation.
        _history = _history.Undo(changeId, _simulated + 1);
        _simulated++;
    }

    static RecentChangeRefusal Refused(UndoProblem problem) => new(problem.Message, problem.Code);

    async Task<LevelingTargetHistory?> History()
    {
        if (!_historyRead)
        {
            _history = await context.ReadProtected<LevelingTargetHistory>(
                context.WorkspaceId.Value, new ReadUndoLevelingHistory(context.WorkspaceId));
            _historyRead = true;
        }

        return _history;
    }

    async Task<LevelingTargetBook?> Book()
    {
        if (!_bookRead)
        {
            _book = (await context.ReadProtected<LevelingTargetState>(
                context.WorkspaceId.Value, new ReadUndoLevelingTargets(context.WorkspaceId)))?.ToBook();
            _bookRead = true;
        }

        return _book;
    }
}
