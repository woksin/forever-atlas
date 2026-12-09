using System.Collections.Concurrent;
using Cratis.Chronicle;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.EventSequences;
using Cratis.Chronicle.Keys;
using Cratis.Chronicle.Projections.ModelBound;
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

    internal static bool IsKnown(EventSourceId source) => _retired.ContainsKey(source.Value);

    internal static void Remember(EventSourceId source) => _retired.TryAdd(source.Value, 0);

    // Outside a command there is no decision to protect: read the facts directly. A command decides through
    // CheckSourceRetirement instead, so that a later retirement invalidates its pending append.
    async Task<bool> HasBarrier(EventSourceId source)
    {
        if (IsKnown(source)) return true;
        if (!await store.EventLog.IsStreamCompleted(ClosedStreamScope.ForEventSource(source)) && !await HasRetirementFact(source)) return false;
        Remember(source);
        return true;
    }

    async Task<bool> HasRetirementFact(EventSourceId source)
    {
        var facts = await store.EventLog.GetForEventSourceIdAndEventTypes(source,
            [store.EventTypes.GetEventTypeFor(typeof(WorkspaceDeleted)), store.EventTypes.GetEventTypeFor(typeof(WorkspaceSourceRetired))]);
        return facts.Count != 0;
    }
}

/// <summary>Retirement facts folded only from the source being checked.</summary>
[Passive, ReadModel]
internal record SourceRetirement(
    [Key] EventSourceId Id,
    [SetValue<WorkspaceDeleted>(true)] bool Deleted,
    [SetValue<WorkspaceSourceRetired>(true)] bool Retired)
{
    internal bool IsRetired => Deleted || Retired;
}
