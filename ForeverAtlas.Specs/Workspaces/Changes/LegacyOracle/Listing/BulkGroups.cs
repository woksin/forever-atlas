// Frozen legacy oracle (D5, D25): no new members.
using Cratis.Chronicle.Events;
using ForeverAtlas.Workspaces.Changes.BulkEditing;

namespace ForeverAtlas.Workspaces.Changes.Listing;

internal partial record RecentChanges
{
    internal static RecentChanges Reduce(BulkEditRecorded recorded, RecentChanges? current, EventContext context) =>
        (current ?? Empty(context)).Add(new(
            (long)context.SequenceNumber.Value, context.Occurred, RecentChangeKind.BulkEdit, [], null, null, null, null, [], [], null,
            CorrelationId: Correlation(context), Bulk: recorded));

    internal static RecentChanges Reduce(BulkEditUndone undone, RecentChanges? current, EventContext context)
    {
        var state = current ?? Empty(context);
        return state with { Entries = [.. state.Entries.Select(entry => entry.Id == undone.ChangeId ? entry with { Undone = true } : entry)] };
    }
}
