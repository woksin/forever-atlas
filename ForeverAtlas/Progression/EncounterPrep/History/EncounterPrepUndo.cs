using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using Cratis.Chronicle.EventSequences;
using ForeverAtlas.Progression.EncounterPrep.Listing;
using ForeverAtlas.Progression.EncounterPrep.Removing;
using ForeverAtlas.Progression.EncounterPrep.Saving;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Undoing;

namespace ForeverAtlas.Progression.EncounterPrep.History;

static class EncounterPrepUndo
{
    /// <summary>
    /// Decides the undo of one note change: the event that writes the earlier note back, or the refusal. The earlier
    /// note is put back only when the book still holds what the change left, and never in a demo workspace.
    /// </summary>
    internal static (object? Compensation, UndoProblem? Problem) Decide(
        Guid streamId, WorkspaceId workspace, bool isDemo, EncounterPrepEntry change, EncounterPrepBook? book)
    {
        if (streamId != workspace.Value || isDemo) return (null, UndoProblem.StateChanged);
        if (book?.Find(change.Key) != change.After ||
            (change.After is null && change.Before is not null && book?.Entries.Length >= EncounterPrepBook.MaximumEntries))
            return (null, UndoProblem.StateChanged);
        return (change.Before is { } before ? new EncounterPrepNoteSaved(workspace, before)
            : new EncounterPrepNoteRemoved(workspace, change.Key), null);
    }
}

/// <summary>
/// The undo of encounter prep note changes for one command. The history and the notes are read once, through protected
/// reads, and every undone member folds its compensation into both, so a later member is decided against what the
/// earlier ones leave.
/// </summary>
/// <param name="context">What the command has at hand.</param>
sealed class EncounterPrepUndoPlan(RecentChangeUndoContext context) : IRecentChangeUndo
{
    // Ids the simulated entries take; real sequence numbers stay far below them.
    const long SimulatedBase = long.MaxValue / 2;

    EncounterPrepHistory? _history;
    EncounterPrepBook? _book;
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

        var (compensation, problem) = EncounterPrepUndo.Decide(stream.Value, context.WorkspaceId, context.Workspace.IsDemo, entry, await Book());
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
                EncounterPrepNoteSaved saved => EncounterPrepBook.Reduce(saved, _book),
                EncounterPrepNoteRemoved removed => EncounterPrepBook.Reduce(removed, _book),
                _ => _book
            };
        }

        // The marker of the undo follows its compensation.
        _history = _history.Undo(changeId, _simulated + 1);
        _simulated++;
    }

    static RecentChangeRefusal Refused(UndoProblem problem) => new(problem.Message, problem.Code);

    async Task<EncounterPrepHistory?> History()
    {
        if (!_historyRead)
        {
            _history = await context.ReadProtected<EncounterPrepHistory>(
                context.WorkspaceId.Value, new ReadUndoEncounterPrepHistory(context.WorkspaceId));
            _historyRead = true;
        }

        return _history;
    }

    async Task<EncounterPrepBook?> Book()
    {
        if (!_bookRead)
        {
            _book = await context.ReadProtected<EncounterPrepBook>(
                context.WorkspaceId.Value, new ReadUndoEncounterPrepBook(context.WorkspaceId));
            _bookRead = true;
        }

        return _book;
    }
}

// Protocol-only protected reads of the undo plan, like those in UndoDependencies: the history and the notes of the workspace stream.
[Command, ProtocolOnly]
internal sealed record ReadUndoEncounterPrepHistory(WorkspaceId WorkspaceSource)
{
    public UndoSnapshot<EncounterPrepHistory> Handle([LookUpBy(nameof(WorkspaceSource))] EncounterPrepHistory? history) => UndoReadProtection.Snapshot(history);
}

[Command, ProtocolOnly]
internal sealed record ReadUndoEncounterPrepBook(WorkspaceId WorkspaceSource)
{
    public UndoSnapshot<EncounterPrepBook> Handle([LookUpBy(nameof(WorkspaceSource))] EncounterPrepBook? notes) => UndoReadProtection.Snapshot(notes);
}
