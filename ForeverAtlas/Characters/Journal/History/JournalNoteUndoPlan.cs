using Cratis.Chronicle.EventSequences;
using ForeverAtlas.Characters.Journal.Adding;
using ForeverAtlas.Characters.Journal.Deleting;
using ForeverAtlas.Characters.Journal.Listing;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Undoing;

namespace ForeverAtlas.Characters.Journal.History;

/// <summary>
/// The undo of journal note changes for one command. The history and the notes are read once, through protected
/// reads, and every undone member folds its compensation into both, so a later member is decided against what the
/// earlier ones leave.
/// </summary>
/// <param name="context">What the command has at hand.</param>
sealed class JournalNoteUndoPlan(RecentChangeUndoContext context) : IRecentChangeUndo
{
    // Ids the simulated entries take; real sequence numbers stay far below them.
    const long SimulatedBase = long.MaxValue / 2;

    JournalNoteHistory? _history;
    JournalNoteBook? _notes;
    bool _historyRead;
    bool _notesRead;
    long _simulated = SimulatedBase;
    DateTimeOffset _now;

    /// <inheritdoc/>
    public async Task<IEnumerable<ContributedChange>> Changes(IReadOnlyCollection<ChangeStreamId> streams) =>
        streams.Any(IsWorkspace) && await History() is { } history ? history.ToChanges() : [];

    /// <inheritdoc/>
    public async Task<(IEnumerable<EventForEventSourceId> Events, RecentChangeRefusal? Refusal)> Decide(ChangeStreamId stream, long changeId, DateTimeOffset now)
    {
        _now = now;
        if (!IsWorkspace(stream) || await History() is not { } history || history.Find(changeId) is not { } entry)
            return ([], Refused(UndoProblem.StateChanged));

        var (compensation, problem) = JournalNoteUndo.Decide(context.Workspace, entry, await Notes());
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
                JournalNoteDeleted deleted => JournalNoteBook.Reduce(deleted, _notes),
                JournalNoteRestored restored => JournalNoteHistory.Fold(_notes, context.WorkspaceId, restored),
                _ => _notes
            };
        }

        // The marker of the undo follows its compensation.
        _history = _history.Undo(changeId, _simulated + 1);
        _simulated++;
    }

    static RecentChangeRefusal Refused(UndoProblem problem) => new(problem.Message, problem.Code);

    bool IsWorkspace(ChangeStreamId stream) => stream.Value == context.WorkspaceId.Value;

    async Task<JournalNoteHistory?> History()
    {
        if (!_historyRead)
        {
            _history = await context.ReadProtected<JournalNoteHistory>(context.WorkspaceId.Value, new ReadUndoJournalNoteHistory(context.WorkspaceId));
            _historyRead = true;
        }

        return _history;
    }

    async Task<JournalNoteBook?> Notes()
    {
        if (!_notesRead)
        {
            _notes = await context.ReadProtected<JournalNoteBook>(context.WorkspaceId.Value, new ReadUndoJournalNoteBook(context.WorkspaceId));
            _notesRead = true;
        }

        return _notes;
    }
}
