using Cratis.Chronicle;
using Cratis.Chronicle.EventSequences;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Workspaces.Workspace.Erasure.Erasing;

internal enum EraseOutcome { Accepted, InvalidConfirmation, NotDeleted, AlreadyRequested, NothingToRetry }

// The owner-only endpoints are the only binding for this command. Do not register it as an MCP tool or public Arc route.
internal sealed record EraseWorkspace(Guid WorkspaceId, string Confirmation)
{
    internal async Task<EraseOutcome> Handle(OwnerProof proof, ErasureJournal journal, IEventStore store, TimeProvider time)
    {
        if (!IsConfirmed(Confirmation)) return EraseOutcome.InvalidConfirmation;
        if (await journal.Status(WorkspaceId) is not null) return EraseOutcome.AlreadyRequested;
        var deleted = store.EventTypes.GetEventTypeFor(typeof(WorkspaceDeleted));
        var tombstone = await store.EventLog.GetForEventSourceIdAndEventTypes(WorkspaceId, [deleted]);
        if (tombstone.Count == 0) return EraseOutcome.NotDeleted;
        await journal.Append(WorkspaceId, new WorkspaceErasureRequested(Guid.NewGuid(), time.GetUtcNow(), proof));
        return EraseOutcome.Accepted;
    }

    internal static bool IsConfirmed(string? confirmation) => string.Equals(confirmation, "ERASE", StringComparison.Ordinal);
}
