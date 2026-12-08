using Cratis.Chronicle.EventSequences;
using ForeverAtlas.Characters.Talents.Plans;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Undoing;

namespace ForeverAtlas.Characters.Talents.History;

/// <summary>
/// The undo of talent plan changes for one command. Each character's history and plans are read once, through protected
/// reads, and every undone member folds its compensation into both, so a later member is decided against what the
/// earlier ones leave.
/// </summary>
/// <param name="context">What the command has at hand.</param>
sealed class TalentPlanUndoPlan(RecentChangeUndoContext context) : IRecentChangeUndo
{
    // Ids the simulated entries take; real sequence numbers stay far below them.
    const long SimulatedBase = long.MaxValue / 2;

    readonly Dictionary<Guid, TalentPlanHistory?> _histories = [];
    readonly Dictionary<Guid, CharacterTalentPlans?> _plans = [];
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

        var (compensation, problem) = TalentPlanUndo.Decide(
            context.WorkspaceId, history.Id, entry, await context.Character(stream.Value), context.Workspace, await Plans(stream.Value));
        return compensation is null
            ? ([], Refused(problem!))
            : ([new EventForEventSourceId(stream, compensation)], null);
    }

    /// <inheritdoc/>
    public void Applied(ChangeStreamId stream, long changeId, IEnumerable<EventForEventSourceId> events)
    {
        if (!_histories.TryGetValue(stream.Value, out var history) || history is null) return;

        foreach (var restored in events.Select(appended => appended.Event).OfType<TalentPlanChangeRestored>())
        {
            history = history.After(restored, ++_simulated, _now);
            _plans[stream.Value] = history.Plans;
        }

        // The marker of the undo follows its compensation.
        _histories[stream.Value] = history.Undo(changeId, _simulated + 1);
        _simulated++;
    }

    static RecentChangeRefusal Refused(UndoProblem problem) => new(problem.Message, problem.Code);

    async Task<TalentPlanHistory?> History(Guid stream)
    {
        if (!_histories.TryGetValue(stream, out var history))
            _histories[stream] = history = await context.ReadProtected<TalentPlanHistory>(stream, new ReadUndoTalentPlanHistory(stream));
        return history;
    }

    async Task<CharacterTalentPlans?> Plans(Guid stream)
    {
        if (!_plans.TryGetValue(stream, out var plans))
            _plans[stream] = plans = await context.ReadProtected<CharacterTalentPlans>(stream, new ReadUndoCurrentTalentPlans(stream));
        return plans;
    }
}
