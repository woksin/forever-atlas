using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Workspaces.Changes.BulkEditing;

/// <summary>Records which authored events form one undoable action. No inverse is stored in the event.</summary>
[OwnedBy(EventOwnership.ViaSource)]
[EventType("bulk-edit-recorded")]
public record BulkEditRecorded(Guid GroupId, int ChangeCount, Guid[] StreamIds)
{
    const string Prefix = "atlas-bulk-";

    internal static string TagFor(Guid id) => $"{Prefix}{id:N}";

    internal static Guid? GroupOf(EventContext context)
    {
        foreach (var tag in context.Tags ?? [])
            if (tag.Value.StartsWith(Prefix, StringComparison.Ordinal) && Guid.TryParseExact(tag.Value[Prefix.Length..], "N", out var id)) return id;
        return null;
    }
}

/// <summary>The entire group was put back or removed by its original journal compensations.</summary>
[OwnedBy(EventOwnership.ViaSource)]
[EventType("bulk-edit-undone")]
public record BulkEditUndone(long ChangeId);
