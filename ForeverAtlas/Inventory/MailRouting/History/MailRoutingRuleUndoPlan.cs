using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using Cratis.Chronicle.EventSequences;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.MailRouting.Listing;
using ForeverAtlas.Inventory.MailRouting.Removing;
using ForeverAtlas.Inventory.MailRouting.Restoring;
using ForeverAtlas.Inventory.MailRouting.Updating;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Journal;
using ForeverAtlas.Workspaces.Changes.Undoing;

namespace ForeverAtlas.Inventory.MailRouting.History;

/// <summary>Decides a command's mail routing undos against the state its preceding members would leave.</summary>
sealed class MailRoutingRuleUndoPlan(RecentChangeUndoContext context) : IRecentChangeUndo
{
    const string CannotBeUndone = "That change cannot be undone.";

    readonly Dictionary<Guid, MailRoutingRuleHistory?> _histories = [];
    // Real sequence numbers are lower than any of the simulated entries.
    ulong _simulated = ulong.MaxValue / 4;
    DateTimeOffset _now;
    int? _rules;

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
            return ([], new(CannotBeUndone));

        if (entry.Kind == RecentChangeKind.MailRuleRemoved && entry.Before is { } before && history.Current is null)
            return await Restore(stream, before);

        var compensation = UndoExistingRule(entry, history.Current);
        return compensation is null ? ([], new(CannotBeUndone)) : ([new EventForEventSourceId(stream, compensation)], null);
    }

    /// <inheritdoc/>
    public void Applied(ChangeStreamId stream, long changeId, IEnumerable<EventForEventSourceId> events)
    {
        if (!_histories.TryGetValue(stream.Value, out var history) || history is null) return;

        EventContext Next() => EventContext.EmptyWithEventSourceId(stream) with { Occurred = _now, SequenceNumber = ++_simulated };
        foreach (var appended in events) history = history.After(appended.Event, Next());
        _histories[stream.Value] = history.After(new StreamChangeUndone(changeId), Next());
    }

    async Task<MailRoutingRuleHistory?> History(ChangeStreamId stream)
    {
        if (!_histories.TryGetValue(stream.Value, out var history))
        {
            history = await context.ReadProtected<MailRoutingRuleHistory>(stream.Value, new ReadUndoMailRoutingRuleHistory(new(stream.Value)));
            _histories[stream.Value] = history;
        }
        return history;
    }

    static object? UndoExistingRule(MailRoutingRuleEntry entry, MailRoutingRule? current) => entry.Kind switch
    {
        RecentChangeKind.MailRuleDefined when current is not null => new MailRoutingRuleRemoved(),
        RecentChangeKind.MailRuleUpdated when entry.Before is { } before && current is not null =>
            new MailRoutingRuleUpdated(before.Name, before.Match, before.ItemIds, before.PlanId, before.DestinationId, before.KeepOnSource, before.Priority),
        _ => null
    };

    async Task<(IEnumerable<EventForEventSourceId> Events, RecentChangeRefusal? Refusal)> Restore(ChangeStreamId stream, MailRoutingRule before)
    {
        if (await RuleCount() >= MailRoutingLimits.MaxRulesPerWorkspace)
            return ([], new($"A workspace holds at most {MailRoutingLimits.MaxRulesPerWorkspace} routing rules. Remove one first."));

        return ([new EventForEventSourceId(stream, new MailRoutingRuleRestored(before.WorkspaceId, before.Name, before.Match, before.ItemIds,
            before.PlanId, before.DestinationId, before.KeepOnSource, before.Priority, before.DefinedAt))], null);
    }

    // Like the legacy undo, keep the stored count as the baseline and include rule removals/restorations already decided.
    async Task<int> RuleCount() =>
        (_rules ??= (await context.ReadAdvisory<UndoMailRoutingRuleCount>(new CountUndoMailRoutingRules(context.WorkspaceId))).Rules) +
        context.Decided.Sum(appended => appended.Event switch
        {
            MailRoutingRuleRemoved => -1,
            MailRoutingRuleRestored => 1,
            _ => 0
        });
}

[Command, ProtocolOnly]
internal sealed record ReadUndoMailRoutingRuleHistory(MailRoutingRuleId ChangeSource)
{
    public UndoSnapshot<MailRoutingRuleHistory> Handle([LookUpBy(nameof(ChangeSource))] MailRoutingRuleHistory? history) => UndoReadProtection.Snapshot(history);
}

[Command, ProtocolOnly]
internal sealed record CountUndoMailRoutingRules(WorkspaceId WorkspaceId)
{
    [Unprotected("The workspace rule limit is advisory, as when defining a rule: a concurrent addition may pass it by one. The rule's own history guards the restore.")]
    public async Task<UndoMailRoutingRuleCount> Handle(IReadModels models) =>
        new((await models.Current<MailRoutingRule>(rule => rule.WorkspaceId == WorkspaceId)).Count);
}

internal sealed record UndoMailRoutingRuleCount(int Rules);
