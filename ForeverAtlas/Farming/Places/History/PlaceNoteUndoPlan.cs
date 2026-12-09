using Cratis.Chronicle.EventSequences;
using ForeverAtlas.Farming.Places.Listing;
using ForeverAtlas.Farming.Places.Removing;
using ForeverAtlas.Farming.Places.Saving;
using ForeverAtlas.Goals.Tree;
using ForeverAtlas.Goals.Tree.Archiving;
using ForeverAtlas.Goals.Tree.Restoring;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Undoing;

namespace ForeverAtlas.Farming.Places.History;

/// <summary>
/// The undo of place note changes for one command. The history, the notes and the goals are read once, through
/// protected reads, and every undone member folds its compensation into the history and the notes, so a later member
/// is decided against what the earlier ones leave. The goals also take in the goals the earlier members of a group
/// archive or restore, so a note is put back on a goal the same group restores.
/// </summary>
/// <param name="context">What the command has at hand.</param>
sealed class PlaceNoteUndoPlan(RecentChangeUndoContext context) : IRecentChangeUndo
{
    // Ids the simulated entries take; real sequence numbers stay far below them.
    const long SimulatedBase = long.MaxValue / 2;

    PlaceNoteHistory? _history;
    PlaceNoteBook? _notes;
    GoalTree? _goals;
    bool _historyRead;
    bool _notesRead;
    bool _goalsRead;
    int _goalsFolded;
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

        var (compensation, problem) = PlaceNoteUndo.Decide(!context.Workspace.IsDeleted, entry, await Notes(), await Goals());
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
            _notes = appended.Event switch
            {
                PlaceNoteRemoved removed => PlaceNoteHistory.Fold(_notes, removed),
                PlaceNoteRestored restored => PlaceNoteHistory.Fold(_notes, context.WorkspaceId, restored),
                _ => _notes
            };
        }

        // The marker of the undo follows its compensation.
        _history = _history.Undo(changeId, _simulated + 1);
        _simulated++;
    }

    static RecentChangeRefusal Refused(UndoProblem problem) => new(problem.Message, problem.Code);

    async Task<PlaceNoteHistory?> History()
    {
        if (!_historyRead)
        {
            _history = await context.ReadProtected<PlaceNoteHistory>(context.WorkspaceId.Value, new ReadUndoPlaceNoteHistory(context.WorkspaceId));
            _historyRead = true;
        }

        return _history;
    }

    async Task<PlaceNoteBook?> Notes()
    {
        if (!_notesRead)
        {
            _notes = await context.ReadProtected<PlaceNoteBook>(context.WorkspaceId.Value, new ReadUndoPlaceNoteBook(context.WorkspaceId));
            _notesRead = true;
        }

        return _notes;
    }

    async Task<GoalTree?> Goals()
    {
        if (!_goalsRead)
        {
            _goals = await context.ReadProtected<GoalTree>(context.WorkspaceId.Value, new ReadUndoPlaceNoteGoals(context.WorkspaceId));
            _goalsRead = true;
        }

        for (; _goalsFolded < context.Decided.Count; _goalsFolded++) _goals = After(_goals, context.Decided[_goalsFolded]);

        return _goals;
    }

    // Only whether a goal is in the workspace matters here, and of what a group can decide only archiving and restoring change that.
    GoalTree? After(GoalTree? goals, EventForEventSourceId decided)
    {
        if (!IsWorkspace(decided)) return goals;

        var at = EventContext.EmptyWithEventSourceId(context.WorkspaceId) with { Occurred = _now };
        return decided.Event switch
        {
            AccountGoalArchived archived => GoalTree.Reduce(archived, goals, at),
            AccountGoalsRestored restored => GoalTree.Reduce(restored, goals, at),
            _ => goals
        };
    }

    bool IsWorkspace(EventForEventSourceId decided) =>
        Guid.TryParse(decided.EventSourceId.Value, out var stream) && stream == context.WorkspaceId.Value;
}
