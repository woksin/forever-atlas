using Cratis.Chronicle.EventSequences;
using ForeverAtlas.Market.Watchlist.Groups;
using ForeverAtlas.Market.Watchlist.Listing;
using ForeverAtlas.Market.Watchlist.OrganizingItem;
using ForeverAtlas.Market.Watchlist.SettingGroup;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Undoing;

namespace ForeverAtlas.Market.Watchlist.History;

/// <summary>
/// The undo of watchlist changes for one command. Each history and the state it is checked against are read once per
/// stream, through protected reads, and every undone member folds its compensation into both, so a later member is
/// decided against what the earlier ones leave.
/// </summary>
/// <param name="context">What the command has at hand.</param>
sealed class WatchlistUndoPlan(RecentChangeUndoContext context) : IRecentChangeUndo
{
    // Ids the simulated entries take; real sequence numbers stay far below them.
    const long SimulatedBase = long.MaxValue / 2;

    readonly Guid _groupStream = WatchlistGroupsId.For(context.WorkspaceId).Value;
    readonly Dictionary<Guid, WatchlistItemHistory?> _items = [];
    readonly Dictionary<Guid, WatchlistEntry?> _watched = [];
    WatchlistGroupHistory? _groupHistory;
    WatchlistGroups? _groups;
    bool _groupHistoryRead;
    bool _groupsRead;
    long _simulated = SimulatedBase;
    DateTimeOffset _now;

    /// <inheritdoc/>
    public async Task<IEnumerable<ContributedChange>> Changes(IReadOnlyCollection<ChangeStreamId> streams)
    {
        List<ContributedChange> changes = [];
        foreach (var stream in streams.Select(stream => stream.Value).Distinct())
        {
            if (stream == _groupStream) changes.AddRange((await GroupHistory())?.ToChanges() ?? []);
            else changes.AddRange((await ItemHistory(stream))?.ToChanges() ?? []);
        }

        return changes;
    }

    /// <inheritdoc/>
    public async Task<(IEnumerable<EventForEventSourceId> Events, RecentChangeRefusal? Refusal)> Decide(ChangeStreamId stream, long changeId, DateTimeOffset now)
    {
        _now = now;
        var (compensation, problem) = stream.Value == _groupStream
            ? await DecideGroup(changeId)
            : await DecideItem(stream.Value, changeId);
        return compensation is null
            ? ([], new RecentChangeRefusal(problem!.Message, problem.Code))
            : ([new EventForEventSourceId(stream, compensation)], null);
    }

    /// <inheritdoc/>
    public void Applied(ChangeStreamId stream, long changeId, IEnumerable<EventForEventSourceId> events)
    {
        var id = stream.Value;
        foreach (var appended in events.Select(entry => entry.Event))
        {
            ++_simulated;
            if (appended is WatchlistGroupChanged changed && id == _groupStream)
            {
                _groupHistory = _groupHistory?.After(changed, _simulated, _now);
                _groups = WatchlistGroups.Reduce(changed, _groups);
            }
            else if (appended is WatchlistItemOrganized organized && _items.TryGetValue(id, out var history))
            {
                _items[id] = history?.After(organized, _simulated, _now);
                _watched[id] = WatchlistEntry.Reduce(organized, _watched.GetValueOrDefault(id), EventContext.EmptyWithEventSourceId(stream) with { Occurred = _now });
            }
        }

        // The marker of the undo follows its compensation.
        ++_simulated;
        if (id == _groupStream) _groupHistory = _groupHistory?.Undo(changeId, _simulated);
        else if (_items.TryGetValue(id, out var item)) _items[id] = item?.Undo(changeId, _simulated);
    }

    async Task<(object? Compensation, UndoProblem? Problem)> DecideGroup(long changeId) =>
        await GroupHistory() is { } history && history.Find(changeId) is { } entry
            ? WatchlistUndo.Decide(context.WorkspaceId, entry, history, await Groups())
            : (null, UndoProblem.StateChanged);

    async Task<(object? Compensation, UndoProblem? Problem)> DecideItem(Guid stream, long changeId) =>
        await ItemHistory(stream) is { } history && history.Find(changeId) is { } entry
            ? WatchlistUndo.Decide(context.WorkspaceId, entry, history, await Watched(stream))
            : (null, UndoProblem.StateChanged);

    async Task<WatchlistGroupHistory?> GroupHistory()
    {
        if (!_groupHistoryRead)
        {
            _groupHistory = await context.ReadProtected<WatchlistGroupHistory>(_groupStream, new ReadUndoWatchlistGroupHistory(_groupStream));
            _groupHistoryRead = true;
        }

        return _groupHistory;
    }

    async Task<WatchlistGroups?> Groups()
    {
        if (!_groupsRead)
        {
            _groups = await context.ReadProtected<WatchlistGroups>(_groupStream, new ReadUndoWatchlistGroups(_groupStream));
            _groupsRead = true;
        }

        return _groups;
    }

    async Task<WatchlistItemHistory?> ItemHistory(Guid stream)
    {
        if (!_items.TryGetValue(stream, out var history))
            _items[stream] = history = await context.ReadProtected<WatchlistItemHistory>(stream, new ReadUndoWatchlistItemHistory(stream));
        return history;
    }

    async Task<WatchlistEntry?> Watched(Guid stream)
    {
        if (!_watched.TryGetValue(stream, out var watched))
            _watched[stream] = watched = await context.ReadProtected<WatchlistEntry>(stream, new ReadUndoWatchlistEntry(stream));
        return watched;
    }
}
