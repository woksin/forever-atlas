using Cratis.Chronicle.EventSequences;
using ForeverAtlas.Collections.Goals.Progress;
using ForeverAtlas.Goals.Gold.Progress;
using ForeverAtlas.Goals.Tree;
using ForeverAtlas.Goals.Tree.Archiving;
using ForeverAtlas.Goals.Tree.Completing;
using ForeverAtlas.Goals.Tree.Editing;
using ForeverAtlas.Goals.Tree.Linking;
using ForeverAtlas.Goals.Tree.Renaming;
using ForeverAtlas.Goals.Tree.Restoring;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Undoing;

namespace ForeverAtlas.Goals.History;

/// <summary>
/// The undo of goal changes for one command. The history, the goal tree, the gold goals and the collection goals are
/// read once, through protected reads, and every undone member folds its compensation into all four with the read
/// models' own reducers, so a later member is decided against what the earlier ones leave.
/// </summary>
/// <param name="context">What the command has at hand.</param>
sealed class GoalUndoPlan(RecentChangeUndoContext context) : IRecentChangeUndo
{
    // Sequence numbers the simulated events take; real ones stay far below them.
    const long SimulatedBase = long.MaxValue / 2;

    GoalHistory? _history;
    GoalTree? _tree;
    GoldGoalBook? _gold;
    CollectionGoalBook? _collections;
    bool _historyRead;
    bool _goalsRead;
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

        // Within a group the earlier members have already changed the history, so the entry is checked against it again.
        if (RecentChangeUndoPlans.Unavailable(history.AvailabilityOf(entry, now), RecentChangeRefusals.GoalsAndWantedItems) is { } unavailable)
            return ([], unavailable);

        await ReadGoals();
        var (compensation, problem) = await GoalUndo.Decide(context.WorkspaceId, entry, _tree, _gold, _collections, context.Character);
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
            var at = EventContext.EmptyWithEventSourceId(context.WorkspaceId) with { SequenceNumber = (ulong)++_simulated, Occurred = _now };
            _history = _history.After(appended.Event, at);
            Fold(appended.Event, at);
        }

        // The marker of the undo follows its compensation.
        _history = _history.Undo(changeId, _simulated + 1);
        _simulated++;
    }

    static RecentChangeRefusal Refused(UndoProblem problem) => new(problem.Message, problem.Code);

    void Fold(object appended, EventContext at)
    {
        switch (appended)
        {
            case AccountGoalArchived archived: _tree = GoalTree.Reduce(archived, _tree, at); break;
            case AccountGoalRenamed renamed: _tree = GoalTree.Reduce(renamed, _tree, at); break;
            case AccountGoalEditUndone edit: _tree = GoalTree.Reduce(edit, _tree, at); break;
            case AccountGoalLinked linked: _tree = GoalTree.Reduce(linked, _tree, at); break;
            case AccountGoalCompletionMarked marked: _tree = GoalTree.Reduce(marked, _tree, at); break;
            case AccountGoalsRestored restored: _tree = GoalTree.Reduce(restored, _tree, at); break;
            case GoldGoalRestored gold: _gold = GoldGoalBook.Reduce(gold, _gold, at); break;
            case CollectionGoalRestored collection: _collections = CollectionGoalBook.Reduce(collection, _collections, at); break;
        }
    }

    async Task<GoalHistory?> History()
    {
        if (!_historyRead)
        {
            _history = await context.ReadProtected<GoalHistory>(context.WorkspaceId.Value, new ReadUndoGoalHistory(context.WorkspaceId));
            _historyRead = true;
        }

        return _history;
    }

    // All three are read before the first decision, so every later compensation can be folded into them.
    async Task ReadGoals()
    {
        if (_goalsRead) return;

        _tree = await context.ReadProtected<GoalTree>(context.WorkspaceId.Value, new ReadUndoGoalTree(context.WorkspaceId));
        _gold = await context.ReadProtected<GoldGoalBook>(context.WorkspaceId.Value, new ReadUndoGoldGoals(context.WorkspaceId));
        _collections = await context.ReadProtected<CollectionGoalBook>(context.WorkspaceId.Value, new ReadUndoCollectionGoals(context.WorkspaceId));
        _goalsRead = true;
    }
}
