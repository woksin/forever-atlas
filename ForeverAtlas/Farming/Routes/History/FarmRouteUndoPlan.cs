using Cratis.Chronicle.Events;
using Cratis.Chronicle.EventSequences;
using ForeverAtlas.Farming.Routes.ListingAuthored;
using ForeverAtlas.Farming.Routes.SavingAuthored;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Undoing;

namespace ForeverAtlas.Farming.Routes.History;

/// <summary>
/// The undo of authored farm route version changes for one command. The history and the routes are read once, through
/// protected reads, and every undone member folds its compensation into both, so a later member is decided against
/// what the earlier ones leave.
/// </summary>
/// <param name="context">What the command has at hand.</param>
sealed class FarmRouteUndoPlan(RecentChangeUndoContext context) : IRecentChangeUndo
{
    // Ids the simulated entries take; real sequence numbers stay far below them.
    const long SimulatedBase = long.MaxValue / 2;

    FarmRouteHistory? _history;
    AuthoredFarmRouteBook? _book;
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
        if (!IsWorkspace(stream) || await History() is not { } history || history.Find(changeId) is not { } entry)
            return ([], Refused(UndoProblem.StateChanged));

        var (compensation, problem) = FarmRouteUndo.Decide(entry, await Book());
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
            if (appended.Event is FarmRouteCurrentVersionRestored restored)
                _book = AuthoredFarmRouteBook.Reduce(restored, _book, EventContext.EmptyWithEventSourceId(context.WorkspaceId));
        }

        // The marker of the undo follows its compensation.
        _history = _history.Undo(changeId, _simulated + 1);
        _simulated++;
    }

    static RecentChangeRefusal Refused(UndoProblem problem) => new(problem.Message, problem.Code);

    async Task<FarmRouteHistory?> History()
    {
        if (!_historyRead)
        {
            _history = await context.ReadProtected<FarmRouteHistory>(context.WorkspaceId.Value, new ReadUndoFarmRouteHistory(context.WorkspaceId));
            _historyRead = true;
        }

        return _history;
    }

    async Task<AuthoredFarmRouteBook?> Book()
    {
        if (!_bookRead)
        {
            _book = await context.ReadProtected<AuthoredFarmRouteBook>(context.WorkspaceId.Value, new ReadUndoFarmRouteBook(context.WorkspaceId));
            _bookRead = true;
        }

        return _book;
    }
}
