using Cratis.Chronicle.EventSequences;
using ForeverAtlas.Characters.RosterPlan.Plans;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Undoing;

namespace ForeverAtlas.Characters.RosterPlan.History;

/// <summary>
/// The undo of roster plan changes for one command. Each character's history and plan are read once, through protected
/// reads, and every undone member folds its compensation into both, so a later member is decided against what the
/// earlier ones leave.
/// </summary>
/// <param name="context">What the command has at hand.</param>
sealed class RosterPlanUndoPlan(RecentChangeUndoContext context) : IRecentChangeUndo
{
    // Ids the simulated entries take; real sequence numbers stay far below them.
    const long SimulatedBase = long.MaxValue / 2;

    readonly Dictionary<Guid, RosterPlanHistory?> _histories = [];
    readonly Dictionary<Guid, CharacterRosterPlan?> _plans = [];
    long _simulated = SimulatedBase;
    DateTimeOffset _now;

    /// <inheritdoc/>
    public async Task<IEnumerable<ContributedChange>> Changes(IReadOnlyCollection<ChangeStreamId> streams)
    {
        List<ContributedChange> changes = [];
        foreach (var stream in streams)
        {
            if (await History(stream.Value) is { } history) changes.AddRange(history.ToChanges());
        }

        return changes;
    }

    /// <inheritdoc/>
    public async Task<(IEnumerable<EventForEventSourceId> Events, RecentChangeRefusal? Refusal)> Decide(ChangeStreamId stream, long changeId, DateTimeOffset now)
    {
        _now = now;
        if (await History(stream.Value) is not { } history || history.Find(changeId) is not { } entry)
            return ([], Refused(UndoProblem.StateChanged));

        var (compensation, problem) = RosterPlanUndo.Decide(
            context.WorkspaceId, history, entry, await context.Character(stream.Value), context.Workspace, await Plan(stream.Value));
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
            if (appended.Event is RosterPlanRestored restored)
                _plans[stream.Value] = new(history.Id, restored.WorkspaceId, restored.Plan);
        }

        // The marker of the undo follows its compensation.
        _histories[stream.Value] = history.Undo(changeId, _simulated + 1);
        _simulated++;
    }

    static RecentChangeRefusal Refused(UndoProblem problem) => new(problem.Message, problem.Code);

    async Task<RosterPlanHistory?> History(Guid stream)
    {
        if (!_histories.TryGetValue(stream, out var history))
            _histories[stream] = history = await context.ReadProtected<RosterPlanHistory>(stream, new ReadUndoRosterPlanHistory(stream));
        return history;
    }

    async Task<CharacterRosterPlan?> Plan(Guid stream)
    {
        if (!_plans.TryGetValue(stream, out var plan))
            _plans[stream] = plan = await context.ReadProtected<CharacterRosterPlan>(stream, new ReadUndoCurrentRosterPlan(stream));
        return plan;
    }
}
