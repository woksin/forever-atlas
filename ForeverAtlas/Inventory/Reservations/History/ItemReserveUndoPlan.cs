using Cratis.Chronicle.EventSequences;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Undoing;

namespace ForeverAtlas.Inventory.Reservations.History;

/// <summary>
/// The undo of item reserve changes for one command. Each reserve's history is read once, through a protected read, and
/// every undone member folds its compensation into it, so a later member is decided against what the earlier ones leave.
/// </summary>
/// <param name="context">What the command has at hand.</param>
sealed class ItemReserveUndoPlan(RecentChangeUndoContext context) : IRecentChangeUndo
{
    // Ids the simulated entries take; real sequence numbers stay far below them.
    const long SimulatedBase = long.MaxValue / 2;

    readonly Dictionary<Guid, ItemReserveHistory?> _histories = [];
    long _simulated = SimulatedBase;
    DateTimeOffset _now;

    /// <inheritdoc/>
    public async Task<IEnumerable<ContributedChange>> Changes(IReadOnlyCollection<ChangeStreamId> streams)
    {
        List<ContributedChange> changes = [];
        foreach (var stream in streams)
        {
            if (await History(stream) is { } history) changes.AddRange(history.ToChanges());
        }

        return changes;
    }

    /// <inheritdoc/>
    public async Task<(IEnumerable<EventForEventSourceId> Events, RecentChangeRefusal? Refusal)> Decide(ChangeStreamId stream, long changeId, DateTimeOffset now)
    {
        _now = now;
        if (await History(stream) is not { } history || history.Find(changeId) is not { } entry)
            return ([], new(UndoProblem.StateChanged.Message, UndoProblem.StateChanged.Code));

        var (compensation, problem) = ItemReserveUndo.Decide(context.WorkspaceId, entry.Before, history.Current);
        return compensation is null
            ? ([], new(problem ?? ItemReserveUndo.CannotBeUndone))
            : ([new EventForEventSourceId(stream, compensation)], null);
    }

    /// <inheritdoc/>
    public void Applied(ChangeStreamId stream, long changeId, IEnumerable<EventForEventSourceId> events)
    {
        if (!_histories.TryGetValue(stream.Value, out var history) || history is null) return;

        foreach (var appended in events) history = history.After(appended.Event, ++_simulated, _now);

        // The marker of the undo follows its compensation.
        _histories[stream.Value] = history.Undo(changeId, _simulated + 1);
        _simulated++;
    }

    async Task<ItemReserveHistory?> History(ChangeStreamId stream)
    {
        if (!_histories.TryGetValue(stream.Value, out var history))
        {
            history = await context.ReadProtected<ItemReserveHistory>(stream.Value, new ReadUndoItemReserveHistory(new ItemReserveId(stream.Value)));
            _histories[stream.Value] = history;
        }

        return history;
    }
}
