using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using Cratis.Chronicle.EventSequences;
using ForeverAtlas.Market.Deals.BuyRules;
using ForeverAtlas.Market.Deals.BuyRules.Removing;
using ForeverAtlas.Market.Deals.BuyRules.Setting;
using ForeverAtlas.Market.Deals.Preferences;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Undoing;

namespace ForeverAtlas.Market.Deals.History;

/// <summary>
/// Decides the undo of one buy rule change: the single event that writes the earlier rule back to the stream, or the
/// reason it is refused.
/// </summary>
static class BuyRuleUndo
{
    internal static readonly UndoProblem AtRuleLimit = new("The workspace is at its buy-rule limit.");

    internal static (object? Compensation, UndoProblem? Problem) Decide(BuyRuleEntry change, BuyRuleHistory history)
    {
        if (change.Before is not { } before) return (new AuctionBuyRuleRemoved(change.Scope), null);

        // Putting back a removed rule adds one, which the limit on rules can refuse.
        return history.Rules.Length >= BuyRule.MaximumRules && !history.Rules.Any(rule => rule.Scope == change.Scope)
            ? (null, AtRuleLimit)
            : (new AuctionBuyRuleSet(before), null);
    }
}

/// <summary>
/// The undo of buy rule changes for one command. The history is read once, through a protected read, and every undone
/// member folds its compensation into it, so a later member is decided against what the earlier ones leave.
/// </summary>
/// <param name="context">What the command has at hand.</param>
sealed class BuyRuleUndoPlan(RecentChangeUndoContext context) : IRecentChangeUndo
{
    // Ids the simulated entries take; real sequence numbers stay far below them.
    const long SimulatedBase = long.MaxValue / 2;

    readonly Guid _stream = DealPreferencesId.For(context.WorkspaceId).Value;
    BuyRuleHistory? _history;
    bool _read;
    long _simulated = SimulatedBase;
    DateTimeOffset _now;

    /// <inheritdoc/>
    public async Task<IEnumerable<ContributedChange>> Changes(IReadOnlyCollection<ChangeStreamId> streams) =>
        streams.Any(stream => stream.Value == _stream) && await History() is { } history ? history.ToChanges(context.WorkspaceId) : [];

    /// <inheritdoc/>
    public async Task<(IEnumerable<EventForEventSourceId> Events, RecentChangeRefusal? Refusal)> Decide(ChangeStreamId stream, long changeId, DateTimeOffset now)
    {
        _now = now;
        var (compensation, problem) = stream.Value == _stream && await History() is { } history && history.Find(changeId) is { } entry
            ? BuyRuleUndo.Decide(entry, history)
            : (null, UndoProblem.StateChanged);
        return compensation is null
            ? ([], new RecentChangeRefusal(problem!.Message, problem.Code))
            : ([new EventForEventSourceId(stream, compensation)], null);
    }

    /// <inheritdoc/>
    public void Applied(ChangeStreamId stream, long changeId, IEnumerable<EventForEventSourceId> events)
    {
        if (stream.Value != _stream) return;
        foreach (var appended in events.Select(entry => entry.Event)) _history = _history?.After(appended, ++_simulated, _now);

        // The marker of the undo follows its compensation.
        _history = _history?.Undo(changeId, ++_simulated);
    }

    async Task<BuyRuleHistory?> History()
    {
        if (!_read)
        {
            _history = await context.ReadProtected<BuyRuleHistory>(_stream, new ReadUndoBuyRuleHistory(_stream));
            _read = true;
        }

        return _history;
    }
}

// Protocol-only protected read of the undo plan, like those in UndoDependencies.
[Command, ProtocolOnly]
internal sealed record ReadUndoBuyRuleHistory(Guid ChangeSource)
{
    public UndoSnapshot<BuyRuleHistory> Handle([LookUpBy(nameof(ChangeSource))] BuyRuleHistory? history) => UndoReadProtection.Snapshot(history);
}
