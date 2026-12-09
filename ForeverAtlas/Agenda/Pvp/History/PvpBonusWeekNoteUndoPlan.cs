using Cratis.Chronicle.EventSequences;
using ForeverAtlas.Agenda.Pvp.NoteSetting;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Undoing;

namespace ForeverAtlas.Agenda.Pvp.History;

/// <summary>
/// The undo of bonus-week note changes for one command. The history and the note are read once, through protected reads,
/// and every undone member folds its compensation into both, so a later member is decided against what the earlier ones leave.
/// </summary>
/// <param name="context">What the command has at hand.</param>
sealed class PvpBonusWeekNoteUndoPlan(RecentChangeUndoContext context) : IRecentChangeUndo
{
    // Ids the simulated entries take; real sequence numbers stay far below them.
    const long SimulatedBase = long.MaxValue / 2;

    PvpBonusWeekNoteHistory? _history;
    PvpBonusWeekNote? _note;
    bool _historyRead;
    bool _noteRead;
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

        var (compensation, problem) = PvpBonusWeekNoteUndo.Decide(context.Workspace, entry, await Note());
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
            if (appended.Event is PvpBonusWeekNoteSet set) _note = PvpBonusWeekNote.Reduce(set, _note, EventContext.EmptyWithEventSourceId(context.WorkspaceId));
        }

        // The marker of the undo follows its compensation.
        _history = _history.Undo(changeId, _simulated + 1);
        _simulated++;
    }

    static RecentChangeRefusal Refused(UndoProblem problem) => new(problem.Message, problem.Code);

    async Task<PvpBonusWeekNoteHistory?> History()
    {
        if (!_historyRead)
        {
            _history = await context.ReadProtected<PvpBonusWeekNoteHistory>(
                context.WorkspaceId.Value, new ReadUndoPvpBonusWeekNoteHistory(context.WorkspaceId));
            _historyRead = true;
        }

        return _history;
    }

    async Task<PvpBonusWeekNote?> Note()
    {
        if (!_noteRead)
        {
            _note = await context.ReadProtected<PvpBonusWeekNote>(
                context.WorkspaceId.Value, new ReadUndoPvpBonusWeekNoteState(context.WorkspaceId));
            _noteRead = true;
        }

        return _note;
    }
}
