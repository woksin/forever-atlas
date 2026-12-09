using Cratis.Chronicle.EventSequences;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Undoing;

namespace ForeverAtlas.Inventory.Restock.Profile.History;

/// <summary>
/// The undo of restock profile changes for one command. Each profile's history is read once, through a protected read, and
/// every undone member folds its compensation into it, so a later member is decided against what the earlier ones leave.
/// </summary>
/// <param name="context">What the command has at hand.</param>
sealed class RestockProfileUndoPlan(RecentChangeUndoContext context) : IRecentChangeUndo
{
    // Ids the simulated entries take; real sequence numbers stay far below them.
    const long SimulatedBase = long.MaxValue / 2;

    readonly Dictionary<Guid, RestockProfileHistory?> _histories = [];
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

        var (compensation, problem) = await RestockProfileUndo.Decide(
            context.WorkspaceId, context.Workspace, entry.Before, history.Current, context.Character);
        return compensation is null
            ? ([], new(problem ?? RestockProfileUndo.CannotBeUndone))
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

    async Task<RestockProfileHistory?> History(ChangeStreamId stream)
    {
        if (!_histories.TryGetValue(stream.Value, out var history))
        {
            history = await context.ReadProtected<RestockProfileHistory>(stream.Value, new ReadUndoRestockProfileHistory(new RestockProfileId(stream.Value)));
            _histories[stream.Value] = history;
        }

        return history;
    }
}
