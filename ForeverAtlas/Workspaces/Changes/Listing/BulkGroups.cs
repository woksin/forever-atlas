using ForeverAtlas.Workspaces.Changes.BulkEditing;

namespace ForeverAtlas.Workspaces.Changes.Listing;

public partial record RecentChanges
{
    public static RecentChanges Reduce(BulkEditRecorded recorded, RecentChanges? current, EventContext context) =>
        (current ?? Empty(context)).Add(new(
            (long)context.SequenceNumber.Value, context.Occurred, RecentChangeKind.BulkEdit, [], null, null, null, null, [], [], null,
            CorrelationId: Correlation(context), Bulk: recorded));

    public static RecentChanges Reduce(BulkEditUndone undone, RecentChanges? current, EventContext context)
    {
        var state = current ?? Empty(context);
        return state with { Entries = [.. state.Entries.Select(entry => entry.Id == undone.ChangeId ? entry with { Undone = true } : entry)] };
    }
}
