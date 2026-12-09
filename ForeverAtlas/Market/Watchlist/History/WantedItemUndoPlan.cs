using Cratis.Chronicle.EventSequences;
using ForeverAtlas.Market.Watchlist.ListingWantedItems;
using ForeverAtlas.Market.Watchlist.RemovingWantedItem;
using ForeverAtlas.Market.Watchlist.SettingWantedItem;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;

namespace ForeverAtlas.Market.Watchlist.History;

/// <summary>
/// The undo of wanted-item changes for one command. The history and the wanted list are read once, through protected
/// reads, and every undone member folds its compensation into both, so a later member is decided against what the
/// earlier ones leave. The marker that a change was undone is appended by the caller.
/// </summary>
/// <param name="context">What the command has at hand.</param>
sealed class WantedItemUndoPlan(RecentChangeUndoContext context) : IRecentChangeUndo
{
    // Ids the simulated entries take; real sequence numbers stay far below them.
    const long SimulatedBase = long.MaxValue / 2;

    WantedItemHistory? _history;
    WantedList? _wanted;
    bool _historyRead;
    bool _wantedRead;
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
            return ([], RecentChangeRefusals.GoalsAndWantedItems.StateChanged);

        var (compensation, problem) = await WantedItemUndo.Decide(context.WorkspaceId, entry, await Wanted(), context.Character);
        return compensation is null
            ? ([], new RecentChangeRefusal(problem ?? WantedItemUndo.CannotBeUndone))
            : ([new EventForEventSourceId(context.WorkspaceId, compensation)], null);
    }

    /// <inheritdoc/>
    public void Applied(ChangeStreamId stream, long changeId, IEnumerable<EventForEventSourceId> events)
    {
        if (_history is null || !IsWorkspace(stream)) return;

        foreach (var appended in events)
        {
            _history = _history.After(appended.Event, ++_simulated, _now);
            _wanted = appended.Event switch
            {
                WantedItemSet set => With(set),
                WantedItemRemoved removed => WantedList.Reduce(removed, _wanted),
                _ => _wanted
            };
        }

        // The marker of the undo follows its compensation.
        _history = _history.Undo(changeId, _simulated + 1);
        _simulated++;
    }

    // As the wanted list folds the fact: the owner's entry for the item is replaced by the new one.
    WantedList With(WantedItemSet set)
    {
        var list = _wanted ?? new WantedList(context.WorkspaceId, []);
        return list with
        {
            Items = [.. list.Items.Where(item => !item.Matches(set.OwnerId, set.ItemId)), new(set.OwnerId, set.ItemId, set.TargetCopper, set.Note)]
        };
    }

    async Task<WantedItemHistory?> History()
    {
        if (!_historyRead)
        {
            _history = await context.ReadProtected<WantedItemHistory>(
                context.WorkspaceId.Value, new ReadUndoWantedItemHistory(context.WorkspaceId));
            _historyRead = true;
        }

        return _history;
    }

    async Task<WantedList?> Wanted()
    {
        if (!_wantedRead)
        {
            _wanted = await context.ReadProtected<WantedList>(
                context.WorkspaceId.Value, new ReadUndoWantedList(context.WorkspaceId));
            _wantedRead = true;
        }

        return _wanted;
    }
}
