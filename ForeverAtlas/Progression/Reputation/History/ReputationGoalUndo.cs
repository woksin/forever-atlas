using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using Cratis.Chronicle.EventSequences;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Progression.Reputation.Progress;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Undoing;

namespace ForeverAtlas.Progression.Reputation.History;

static class ReputationGoalUndo
{
    internal const string CharacterNotFound = "Character not found in this workspace.";

    /// <summary>
    /// Decides the undo of a reputation goal change: the goal before it is written back when the character is still
    /// active in the workspace and the faction's goal is the one the change left.
    /// </summary>
    /// <param name="workspace">The workspace of the command.</param>
    /// <param name="change">The change to undo.</param>
    /// <param name="character">The character whose stream the change is on.</param>
    /// <param name="current">The character's reputation now.</param>
    /// <returns>The compensating event, or the reason the undo is refused.</returns>
    internal static (object? Compensation, UndoProblem? Problem) Decide(
        WorkspaceId workspace, ReputationGoalEntry change, CharacterDetail? character, ReputationState? current)
    {
        if (character is not { RetiredAt: null } || character.WorkspaceId != workspace)
            return (null, new(CharacterNotFound));
        return ReputationGoalHistory.GoalFor(current, change.Faction) == change.After
            ? (new ReputationGoalRestored(change.Faction, change.Before), null)
            : (null, UndoProblem.StateChanged);
    }
}

/// <summary>
/// The undo of reputation goal changes for one command. Each character's history and reputation are read once, through
/// protected reads, and every undone member folds its compensation into both, so a later member is decided against what
/// the earlier ones leave.
/// </summary>
/// <param name="context">What the command has at hand.</param>
sealed class ReputationGoalUndoPlan(RecentChangeUndoContext context) : IRecentChangeUndo
{
    // Ids the simulated entries take; real sequence numbers stay far below them.
    const long SimulatedBase = long.MaxValue / 2;

    readonly Dictionary<Guid, ReputationGoalHistory?> _histories = [];
    readonly Dictionary<Guid, ReputationState?> _states = [];
    long _simulated = SimulatedBase;
    DateTimeOffset _now;

    /// <inheritdoc/>
    public async Task<IEnumerable<ContributedChange>> Changes(IReadOnlyCollection<ChangeStreamId> streams)
    {
        List<ContributedChange> changes = [];
        foreach (var stream in streams)
        {
            if (await History(stream.Value) is { } history) changes.AddRange(await CharacterChangeStreamOwner.NameWorkspace(context, stream.Value, history.ToChanges()));
        }

        return changes;
    }

    /// <inheritdoc/>
    public async Task<(IEnumerable<EventForEventSourceId> Events, RecentChangeRefusal? Refusal)> Decide(ChangeStreamId stream, long changeId, DateTimeOffset now)
    {
        _now = now;
        if (await History(stream.Value) is not { } history || history.Find(changeId) is not { } entry)
            return ([], Refused(UndoProblem.StateChanged));

        var (compensation, problem) = ReputationGoalUndo.Decide(
            context.WorkspaceId, entry, await context.Character(stream.Value), await State(stream.Value));
        return compensation is null
            ? ([], Refused(problem!))
            : ([new EventForEventSourceId(stream, compensation)], null);
    }

    /// <inheritdoc/>
    public void Applied(ChangeStreamId stream, long changeId, IEnumerable<EventForEventSourceId> events)
    {
        if (!_histories.TryGetValue(stream.Value, out var history) || history is null) return;

        foreach (var appended in events)
        {
            history = history.After(appended.Event, ++_simulated, _now);
            if (appended.Event is ReputationGoalRestored restored)
            {
                _states[stream.Value] = ReputationState.Reduce(
                    restored, _states.GetValueOrDefault(stream.Value), EventContext.EmptyWithEventSourceId(history.Id));
            }
        }

        // The marker of the undo follows its compensation.
        _histories[stream.Value] = history.Undo(changeId, _simulated + 1);
        _simulated++;
    }

    static RecentChangeRefusal Refused(UndoProblem problem) => new(problem.Message, problem.Code);

    async Task<ReputationGoalHistory?> History(Guid stream)
    {
        if (!_histories.TryGetValue(stream, out var history))
            _histories[stream] = history = await context.ReadProtected<ReputationGoalHistory>(stream, new ReadUndoReputationGoalHistory(stream));
        return history;
    }

    async Task<ReputationState?> State(Guid stream)
    {
        if (!_states.TryGetValue(stream, out var state))
            _states[stream] = state = await context.ReadProtected<ReputationState>(stream, new ReadUndoReputationGoals(stream));
        return state;
    }
}

// Protocol-only protected reads of the undo plan, like those in UndoDependencies: the history and the reputation of a character's stream.
[Command, ProtocolOnly]
internal sealed record ReadUndoReputationGoalHistory(Guid CharacterSource)
{
    public UndoSnapshot<ReputationGoalHistory> Handle([LookUpBy(nameof(CharacterSource))] ReputationGoalHistory? history) => UndoReadProtection.Snapshot(history);
}

[Command, ProtocolOnly]
internal sealed record ReadUndoReputationGoals(Guid CharacterSource)
{
    public UndoSnapshot<ReputationState> Handle([LookUpBy(nameof(CharacterSource))] ReputationState? reputation) => UndoReadProtection.Snapshot(reputation);
}
