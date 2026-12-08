using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using Cratis.Chronicle.EventSequences;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Progression.Gear.Plan;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Undoing;

namespace ForeverAtlas.Progression.Gear.History;

static class GearGoalUndo
{
    internal const string CharacterNotFound = "Character not found in this workspace.";

    /// <summary>
    /// Decides the undo of a gear goal change: the slot's goals before it are written back when the character is still
    /// active in the workspace and the slot's goals are the ones the change left.
    /// </summary>
    /// <param name="workspace">The workspace of the command.</param>
    /// <param name="change">The change to undo.</param>
    /// <param name="character">The character whose stream the change is on.</param>
    /// <param name="current">The character's gear plan now.</param>
    /// <returns>The compensating event, or the reason the undo is refused.</returns>
    internal static (object? Compensation, UndoProblem? Problem) Decide(
        WorkspaceId workspace, GearGoalEntry change, CharacterDetail? character, CharacterGearPlan? current)
    {
        if (character is not { RetiredAt: null } || character.WorkspaceId != workspace)
            return (null, new(CharacterNotFound));
        return GearGoalHistory.GoalsFor(current, change.Slot.Value).SequenceEqual(change.After)
            ? (new GearGoalSlotRestored(change.Slot.Value, change.Before), null)
            : (null, UndoProblem.StateChanged);
    }
}

/// <summary>
/// The undo of gear goal changes for one command. Each character's history and gear plan are read once, through
/// protected reads, and every undone member folds its compensation into both, so a later member is decided against what
/// the earlier ones leave.
/// </summary>
/// <param name="context">What the command has at hand.</param>
sealed class GearGoalUndoPlan(RecentChangeUndoContext context) : IRecentChangeUndo
{
    // Ids the simulated entries take; real sequence numbers stay far below them.
    const long SimulatedBase = long.MaxValue / 2;

    readonly Dictionary<Guid, GearGoalHistory?> _histories = [];
    readonly Dictionary<Guid, CharacterGearPlan?> _plans = [];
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

        var (compensation, problem) = GearGoalUndo.Decide(
            context.WorkspaceId, entry, await context.Character(stream.Value), await Plan(stream.Value));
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
            if (appended.Event is GearGoalSlotRestored restored)
            {
                _plans[stream.Value] = CharacterGearPlan.Reduce(
                    restored, _plans.GetValueOrDefault(stream.Value), EventContext.EmptyWithEventSourceId(history.Id));
            }
        }

        // The marker of the undo follows its compensation.
        _histories[stream.Value] = history.Undo(changeId, _simulated + 1);
        _simulated++;
    }

    static RecentChangeRefusal Refused(UndoProblem problem) => new(problem.Message, problem.Code);

    async Task<GearGoalHistory?> History(Guid stream)
    {
        if (!_histories.TryGetValue(stream, out var history))
            _histories[stream] = history = await context.ReadProtected<GearGoalHistory>(stream, new ReadUndoGearGoalHistory(stream));
        return history;
    }

    async Task<CharacterGearPlan?> Plan(Guid stream)
    {
        if (!_plans.TryGetValue(stream, out var plan))
            _plans[stream] = plan = await context.ReadProtected<CharacterGearPlan>(stream, new ReadUndoGearGoals(stream));
        return plan;
    }
}

// Protocol-only protected reads of the undo plan, like those in UndoDependencies: the history and the gear plan of a character's stream.
[Command, ProtocolOnly]
internal sealed record ReadUndoGearGoalHistory(Guid CharacterSource)
{
    public UndoSnapshot<GearGoalHistory> Handle([LookUpBy(nameof(CharacterSource))] GearGoalHistory? history) => UndoReadProtection.Snapshot(history);
}

[Command, ProtocolOnly]
internal sealed record ReadUndoGearGoals(Guid CharacterSource)
{
    public UndoSnapshot<CharacterGearPlan> Handle([LookUpBy(nameof(CharacterSource))] CharacterGearPlan? plan) => UndoReadProtection.Snapshot(plan);
}
