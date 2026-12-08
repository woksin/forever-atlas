// Frozen legacy oracle (D5, D25): no new members.
using Cratis.Chronicle.Events;
using ForeverAtlas.Collections.Goals;
using ForeverAtlas.Collections.Goals.Closing;
using ForeverAtlas.Collections.Goals.Marking;
using ForeverAtlas.Collections.Goals.Progress;
using ForeverAtlas.Collections.Goals.Setting;
using ForeverAtlas.Goals.Gold;
using ForeverAtlas.Goals.Gold.Closing;
using ForeverAtlas.Goals.Gold.Progress;
using ForeverAtlas.Goals.Gold.Setting;

namespace ForeverAtlas.Workspaces.Changes.Listing;

public record GoldGoalChange(GoldGoalId Id, GoldGoal? Before, GoldGoal? After);

public record CollectionTargetChange(CollectionKind Kind, CollectibleId Id, CollectionTarget? Before, CollectionTarget? After);

internal partial record RecentChanges
{
    internal static RecentChanges Reduce(GoldGoalSet set, RecentChanges? current, EventContext context) =>
        (current ?? Empty(context)).GoldChanged(set.GoalId, GoldGoalBook.Reduce(set, current?.GoldGoals, context), context);

    internal static RecentChanges Reduce(GoldGoalClosed closed, RecentChanges? current, EventContext context) =>
        (current ?? Empty(context)).GoldChanged(closed.GoalId, GoldGoalBook.Reduce(closed, current?.GoldGoals, context), context);

    internal static RecentChanges Reduce(GoldGoalRestored restored, RecentChanges? current, EventContext context) =>
        (current ?? Empty(context)).GoldChanged(restored.GoalId, GoldGoalBook.Reduce(restored, current?.GoldGoals, context), context);

    internal static RecentChanges Reduce(CollectionGoalSet set, RecentChanges? current, EventContext context)
    {
        var state = current ?? Empty(context);
        return state.CollectionChanged(set.Kind, set.CollectibleId, CollectionGoalBook.Reduce(set, state.CollectionBook(), context), context);
    }

    internal static RecentChanges Reduce(CollectionProgressMarked mark, RecentChanges? current, EventContext context)
    {
        var state = current ?? Empty(context);
        return state.CollectionChanged(mark.Kind, mark.CollectibleId, CollectionGoalBook.Reduce(mark, state.CollectionBook(), context), context);
    }

    internal static RecentChanges Reduce(CollectionGoalClosed closed, RecentChanges? current, EventContext context)
    {
        var state = current ?? Empty(context);
        return state.CollectionChanged(closed.Kind, closed.CollectibleId, CollectionGoalBook.Reduce(closed, state.CollectionBook(), context), context);
    }

    internal static RecentChanges Reduce(CollectionGoalRestored restored, RecentChanges? current, EventContext context) =>
        (current ?? Empty(context)).CollectionChanged(restored.Kind, restored.CollectibleId, CollectionGoalBook.Reduce(restored, current?.CollectionGoals, context), context);

    CollectionGoalBook CollectionBook() => CollectionGoals ?? new(Id, [], false);

    RecentChanges GoldChanged(GoldGoalId id, GoldGoalBook book, EventContext context)
    {
        var before = GoldGoals?.Find(id);
        var after = book.Find(id);
        if (before == after) return this;
        var label = after ?? before;
        return (this with { GoldGoals = book }).Add(new(
            (long)context.SequenceNumber.Value, context.Occurred, RecentChangeKind.GoldGoalChanged, [$"gold-goal:{id.Value:N}"],
            null, label?.Name, label?.CharacterId, null, [], [], null, CorrelationId: Correlation(context), Gold: new(id, before, after)));
    }

    RecentChanges CollectionChanged(CollectionKind kind, CollectibleId id, CollectionGoalBook book, EventContext context)
    {
        var before = CollectionGoals?.Find(kind, id);
        var after = book.Find(kind, id);
        if (before == after) return this;
        return (this with { CollectionGoals = book }).Add(new(
            (long)context.SequenceNumber.Value, context.Occurred, RecentChangeKind.CollectionGoalChanged, [$"collection-goal:{kind}:{id.Value}"],
            null, null, null, id.Value, [], [], null, CorrelationId: Correlation(context), Collection: new(kind, id, before, after)));
    }
}
