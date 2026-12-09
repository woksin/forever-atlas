// Frozen legacy oracle (D5, D25): no new members.
using Cratis.Chronicle.Events;
using ForeverAtlas.Inventory.Restock.Substitutions;
using ForeverAtlas.Inventory.Restock.Substitutions.Listing;
using ForeverAtlas.Inventory.Restock.Substitutions.Removing;
using ForeverAtlas.Inventory.Restock.Substitutions.Saving;

namespace ForeverAtlas.Workspaces.Changes.Listing;

public record ConsumableGroupChange(ConsumableGroupId Id, ConsumableGroup? Before, ConsumableGroup? After);

internal partial record RecentChanges
{
    internal static RecentChanges Reduce(ConsumableGroupSaved saved, RecentChanges? current, EventContext context)
    {
        var state = current ?? Empty(context);
        return state.GroupChanged(saved.Group.Id, ConsumableGroupBook.Reduce(saved, state.ConsumableGroups), context);
    }

    internal static RecentChanges Reduce(ConsumableGroupRemoved removed, RecentChanges? current, EventContext context)
    {
        var state = current ?? Empty(context);
        return state.GroupChanged(removed.GroupId, ConsumableGroupBook.Reduce(removed, state.ConsumableGroups), context);
    }

    RecentChanges GroupChanged(ConsumableGroupId id, ConsumableGroupBook? book, EventContext context)
    {
        var before = ConsumableGroups?.Find(id);
        var after = book?.Find(id);
        if (after is null ? before is null : after.SameAs(before)) return this;
        return (this with { ConsumableGroups = book }).Add(new(
            (long)context.SequenceNumber.Value, context.Occurred,
            after is null ? RecentChangeKind.ConsumableGroupRemoved : RecentChangeKind.ConsumableGroupSaved,
            [$"consumable-group:{id.Value:N}"], null, null, null, null, [], [], null,
            CorrelationId: Correlation(context), Substitution: new(id, before, after)));
    }

    bool GroupIsAsLeft(ConsumableGroupChange? change)
    {
        if (change is null || ConsumableGroups is not { } book) return false;
        var current = book.Find(change.Id);
        return (change.After is null ? current is null : change.After.SameAs(current)) &&
            (change.Before is null || book.Allows(change.Before));
    }
}
