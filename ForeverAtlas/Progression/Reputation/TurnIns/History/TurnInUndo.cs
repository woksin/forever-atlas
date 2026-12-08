using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using Cratis.Chronicle.EventSequences;
using ForeverAtlas.Progression.Reputation.TurnIns.Planning;
using ForeverAtlas.Progression.Reputation.TurnIns.Removing;
using ForeverAtlas.Progression.Reputation.TurnIns.Saving;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Undoing;

namespace ForeverAtlas.Progression.Reputation.TurnIns.History;

static class TurnInUndo
{
    /// <summary>
    /// Decides the undo of one recipe change: the event that writes the earlier recipe back, or the refusal. The
    /// earlier recipe is put back only when the book still holds what the change left, and never in a demo workspace.
    /// </summary>
    internal static (object? Compensation, UndoProblem? Problem) Decide(
        Guid streamId, WorkspaceId workspace, bool isDemo, TurnInEntry change, TurnInRecipeBook? book)
    {
        if (streamId != workspace.Value || isDemo) return (null, UndoProblem.StateChanged);
        if (book?.Find(change.Faction.Value) != change.After) return (null, UndoProblem.StateChanged);
        if (change.After is null && book?.Recipes.Length >= TurnInRecipeBook.MaximumEntries)
            return (null, UndoProblem.StateChanged);
        return (change.Before is { } before ? new ReputationTurnInSaved(workspace, before)
            : new ReputationTurnInRemoved(workspace, change.Faction.Value), null);
    }
}

/// <summary>
/// The undo of turn-in recipe changes for one command. The history and the recipes are read once, through protected
/// reads, and every undone member folds its compensation into both, so a later member is decided against what the
/// earlier ones leave.
/// </summary>
/// <param name="context">What the command has at hand.</param>
sealed class TurnInUndoPlan(RecentChangeUndoContext context) : IRecentChangeUndo
{
    // Ids the simulated entries take; real sequence numbers stay far below them.
    const long SimulatedBase = long.MaxValue / 2;

    TurnInHistory? _history;
    TurnInRecipeBook? _book;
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

        var (compensation, problem) = TurnInUndo.Decide(stream.Value, context.WorkspaceId, context.Workspace.IsDemo, entry, await Book());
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
                ReputationTurnInSaved saved => TurnInRecipeBook.Reduce(saved, _book),
                ReputationTurnInRemoved removed => TurnInRecipeBook.Reduce(removed, _book),
                _ => _book
            };
        }

        // The marker of the undo follows its compensation.
        _history = _history.Undo(changeId, _simulated + 1);
        _simulated++;
    }

    static RecentChangeRefusal Refused(UndoProblem problem) => new(problem.Message, problem.Code);

    async Task<TurnInHistory?> History()
    {
        if (!_historyRead)
        {
            _history = await context.ReadProtected<TurnInHistory>(
                context.WorkspaceId.Value, new ReadUndoTurnInHistory(context.WorkspaceId));
            _historyRead = true;
        }

        return _history;
    }

    async Task<TurnInRecipeBook?> Book()
    {
        if (!_bookRead)
        {
            _book = await context.ReadProtected<TurnInRecipeBook>(
                context.WorkspaceId.Value, new ReadUndoTurnInRecipes(context.WorkspaceId));
            _bookRead = true;
        }

        return _book;
    }
}

// Protocol-only protected reads of the undo plan, like those in UndoDependencies: the history and the recipes of the workspace stream.
[Command, ProtocolOnly]
internal sealed record ReadUndoTurnInHistory(WorkspaceId WorkspaceSource)
{
    public UndoSnapshot<TurnInHistory> Handle([LookUpBy(nameof(WorkspaceSource))] TurnInHistory? history) => UndoReadProtection.Snapshot(history);
}

[Command, ProtocolOnly]
internal sealed record ReadUndoTurnInRecipes(WorkspaceId WorkspaceSource)
{
    public UndoSnapshot<TurnInRecipeBook> Handle([LookUpBy(nameof(WorkspaceSource))] TurnInRecipeBook? recipes) => UndoReadProtection.Snapshot(recipes);
}
