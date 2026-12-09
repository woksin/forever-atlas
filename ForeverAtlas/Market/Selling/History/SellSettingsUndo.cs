using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using Cratis.Chronicle.EventSequences;
using ForeverAtlas.Market.Selling.Assumptions;
using ForeverAtlas.Market.Selling.Keeping;
using ForeverAtlas.Market.Selling.PostingRules;
using ForeverAtlas.Market.Selling.PostingRules.Removing;
using ForeverAtlas.Market.Selling.PostingRules.Setting;
using ForeverAtlas.Market.Selling.Preferences;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Undoing;

namespace ForeverAtlas.Market.Selling.History;

/// <summary>
/// Decides the undo of one sell settings change: the single event that writes the earlier setting back to the stream,
/// or the reason it is refused.
/// </summary>
static class SellSettingsUndo
{
    internal static readonly UndoProblem AtRuleLimit = new("The workspace is at its posting-rule limit.");

    internal static (object? Compensation, UndoProblem? Problem) Decide(SellSettingsEntry change, SellSettingsHistory history) => change.Kind switch
    {
        RecentChangeKind.SellKeepAdded or RecentChangeKind.SellKeepRemoved when change.ItemId is { } itemId =>
            (new SellKeepItemChanged(itemId, change.Kind == RecentChangeKind.SellKeepRemoved), null),
        RecentChangeKind.AuctionFeeAssumptionsChanged when change.AssumptionsBefore is { } before => (new AuctionFeeAssumptionsSet(before), null),
        RecentChangeKind.AuctionFeeAssumptionsChanged => (new AuctionFeeAssumptionsCleared(), null),
        RecentChangeKind.AuctionPostingRuleChanged => UndoPostingRule(change, history),
        _ => (null, new("That change cannot be undone."))
    };

    static (object? Compensation, UndoProblem? Problem) UndoPostingRule(SellSettingsEntry change, SellSettingsHistory history)
    {
        var scope = PostingRuleScope.FromKey(change.Part);
        if (change.RuleBefore is not { } before) return (new AuctionPostingRuleRemoved(scope), null);

        // Putting back a removed rule adds one, which the limit on rules can refuse.
        return history.PostingRules.Length >= PostingRule.MaximumRules && !history.PostingRules.Any(rule => rule.Scope == scope)
            ? (null, AtRuleLimit)
            : (new AuctionPostingRuleSet(before), null);
    }
}

/// <summary>
/// The undo of sell settings changes for one command. The history is read once, through a protected read, and every
/// undone member folds its compensation into it, so a later member is decided against what the earlier ones leave.
/// </summary>
/// <param name="context">What the command has at hand.</param>
sealed class SellSettingsUndoPlan(RecentChangeUndoContext context) : IRecentChangeUndo
{
    // Ids the simulated entries take; real sequence numbers stay far below them.
    const long SimulatedBase = long.MaxValue / 2;

    readonly Guid _stream = SellPreferencesId.For(context.WorkspaceId).Value;
    SellSettingsHistory? _history;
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
            ? SellSettingsUndo.Decide(entry, history)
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

    async Task<SellSettingsHistory?> History()
    {
        if (!_read)
        {
            _history = await context.ReadProtected<SellSettingsHistory>(_stream, new ReadUndoSellSettingsHistory(_stream));
            _read = true;
        }

        return _history;
    }
}

// Protocol-only protected read of the undo plan, like those in UndoDependencies.
[Command, ProtocolOnly]
internal sealed record ReadUndoSellSettingsHistory(Guid ChangeSource)
{
    public UndoSnapshot<SellSettingsHistory> Handle([LookUpBy(nameof(ChangeSource))] SellSettingsHistory? history) => UndoReadProtection.Snapshot(history);
}
