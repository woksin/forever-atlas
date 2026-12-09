using Cratis.Chronicle.EventSequences;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;

namespace ForeverAtlas.Inventory.Restock.Substitutions.History;

/// <summary>
/// The undo of consumable group changes for one command. The history is read once, through a protected read, and every
/// undone member folds its compensation into it, so a later member is decided against what the earlier ones leave.
/// </summary>
/// <param name="context">What the command has at hand.</param>
sealed class ConsumableGroupUndoPlan(RecentChangeUndoContext context) : IRecentChangeUndo
{
    // Ids the simulated entries take; real sequence numbers stay far below them.
    const long SimulatedBase = long.MaxValue / 2;

    ConsumableGroupHistory? _history;
    bool _historyRead;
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
            return ([], RecentChangeRefusals.GoalsAndWantedItems.StateChanged);

        return ([new EventForEventSourceId(context.WorkspaceId, ConsumableGroupUndo.Decide(context.WorkspaceId, entry))], null);
    }

    /// <inheritdoc/>
    public void Applied(ChangeStreamId stream, long changeId, IEnumerable<EventForEventSourceId> events)
    {
        if (_history is null || !IsWorkspace(stream)) return;

        foreach (var appended in events) _history = _history.After(appended.Event, ++_simulated, _now);

        // The marker of the undo follows its compensation.
        _history = _history.Undo(changeId, _simulated + 1);
        _simulated++;
    }

    bool IsWorkspace(ChangeStreamId stream) => stream.Value == context.WorkspaceId.Value;

    async Task<ConsumableGroupHistory?> History()
    {
        if (!_historyRead)
        {
            _history = await context.ReadProtected<ConsumableGroupHistory>(
                context.WorkspaceId.Value, new ReadUndoConsumableGroupHistory(context.WorkspaceId));
            _historyRead = true;
        }

        return _history;
    }
}
