using System.Collections.Concurrent;
using Cratis.Chronicle;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.EventSequences;
using ForeverAtlas.Workspaces.Workspace.Deletion;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Workspaces.Workspace.Erasure.Barrier;

internal sealed class RetiredSources(IEventStore store, SourceIndexStore? index = null)
{
    // Only durable positive results are cached. A negative check must not survive a concurrent deletion.
    static readonly ConcurrentDictionary<string, byte> _retired = new(StringComparer.Ordinal);

    internal Task<bool> IsRetired(WorkspaceId workspace) => HasBarrier(new EventSourceId(workspace.Value));

    internal async Task<bool> IsRetired(EventSourceId source)
    {
        if (await HasBarrier(source)) return true;
        if (index is null || !Guid.TryParse(source.Value, out var _)) return false;
        var owners = await index.WorkspacesFor(source.Value);
        return owners.Length == 1 && await IsRetired(new WorkspaceId(owners[0]));
    }

    async Task<bool> HasBarrier(EventSourceId source)
    {
        if (_retired.ContainsKey(source.Value)) return true;
        if (await store.EventLog.IsStreamCompleted(ClosedStreamScope.ForEventSource(source)) ||
            (await store.EventLog.GetForEventSourceIdAndEventTypes(source,
                [store.EventTypes.GetEventTypeFor(typeof(WorkspaceDeleted)), store.EventTypes.GetEventTypeFor(typeof(WorkspaceSourceRetired))])).Count != 0)
        {
            _retired.TryAdd(source.Value, 0);
            return true;
        }
        return false;
    }
}
