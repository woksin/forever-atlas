using Cratis.Chronicle.EventSequences;
using ForeverAtlas.Farming.Routes.LinkingSession;
using ForeverAtlas.Farming.Routes.ListingAuthored;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Farming.Sessions.Noting;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Undoing;

namespace ForeverAtlas.Farming.Sessions.History;

/// <summary>
/// The undo of farm session changes for one command. Each session's history and state are read once, through protected
/// reads, and every undone member folds its compensation into both, so a later member on the same session is decided
/// against what the earlier ones leave.
/// </summary>
/// <param name="context">What the command has at hand.</param>
sealed class FarmSessionUndoPlan(RecentChangeUndoContext context) : IRecentChangeUndo
{
    // Ids the simulated entries take; real sequence numbers stay far below them.
    const long SimulatedBase = long.MaxValue / 2;

    readonly Dictionary<Guid, FarmSessionHistory?> _histories = [];
    readonly Dictionary<Guid, FarmSession?> _sessions = [];
    long _simulated = SimulatedBase;
    DateTimeOffset _now;

    /// <inheritdoc/>
    public async Task<IEnumerable<ContributedChange>> Changes(IReadOnlyCollection<ChangeStreamId> streams)
    {
        var changes = new List<ContributedChange>();
        foreach (var stream in streams.Distinct())
            if (await History(stream) is { } history) changes.AddRange(history.ToChanges());
        return changes;
    }

    /// <inheritdoc/>
    public async Task<(IEnumerable<EventForEventSourceId> Events, RecentChangeRefusal? Refusal)> Decide(ChangeStreamId stream, long changeId, DateTimeOffset now)
    {
        _now = now;
        if (await History(stream) is not { } history || history.Find(changeId) is not { } entry)
            return ([], Refused(UndoProblem.StateChanged));

        var (compensation, problem) = await FarmSessionUndo.Decide(context.Workspace, entry, await Session(stream), Routes);
        return compensation is null
            ? ([], Refused(problem!))
            : ([new EventForEventSourceId(new FarmSessionId(stream.Value), compensation)], null);
    }

    /// <inheritdoc/>
    public void Applied(ChangeStreamId stream, long changeId, IEnumerable<EventForEventSourceId> events)
    {
        if (!_histories.TryGetValue(stream.Value, out var history) || history is null) return;

        foreach (var appended in events)
        {
            history = history.After(appended.Event, ++_simulated, _now);
            if (_sessions.TryGetValue(stream.Value, out var session))
            {
                _sessions[stream.Value] = appended.Event switch
                {
                    FarmSessionNoteRemoved removed => FarmSession.Reduce(removed, session),
                    FarmSessionRouteVersionLinked linked => FarmSession.Reduce(linked, session),
                    _ => session
                };
            }
        }

        // The marker of the undo follows its compensation.
        _histories[stream.Value] = history.Undo(changeId, _simulated + 1);
        _simulated++;
    }

    static RecentChangeRefusal Refused(UndoProblem problem) => new(problem.Message, problem.Code);

    // A stream that is not a session of this workspace has no history here.
    async Task<FarmSessionHistory?> History(ChangeStreamId stream)
    {
        if (!_histories.TryGetValue(stream.Value, out var history))
        {
            history = await context.ReadProtected<FarmSessionHistory>(stream.Value, new ReadUndoFarmSessionHistory(new FarmSessionId(stream.Value)));
            _histories[stream.Value] = history = history?.WorkspaceId == context.WorkspaceId ? history : null;
        }

        return history;
    }

    async Task<FarmSession?> Session(ChangeStreamId stream)
    {
        if (!_sessions.TryGetValue(stream.Value, out var session))
        {
            session = await context.ReadProtected<FarmSession>(stream.Value, new ReadUndoFarmSessionState(new FarmSessionId(stream.Value)));
            _sessions[stream.Value] = session;
        }

        return session;
    }

    Task<AuthoredFarmRouteBook?> Routes() =>
        context.ReadProtected<AuthoredFarmRouteBook>(context.WorkspaceId.Value, new ReadUndoFarmSessionRoutes(context.WorkspaceId));
}
