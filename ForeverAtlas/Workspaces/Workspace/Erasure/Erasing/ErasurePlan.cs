using System.Security.Cryptography;
using System.Text.Json;
using Cratis.Chronicle;
using Cratis.Chronicle.Contracts;
using Cratis.Chronicle.Contracts.Observation;
using Cratis.Chronicle.Contracts.Jobs;
using System.Reactive.Linq;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.EventSequences;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Workspaces.Workspace.Erasure.Erasing;

internal sealed class ErasurePlan(IEventStore store, SourceIndexStore index)
{
    internal const string Redacted = "EventRedacted";
    internal const int PageSize = 200;

    IServices Services => ((IChronicleServicesAccessor)store.Connection).Services;

    internal IObservers Observers => Services.Observers;

    internal IObservable<Guid> SuccessfulReplays() => Services.Jobs.ObserveJobs(new() { EventStore = store.Name, Namespace = store.Namespace })
        .Where(result => result.IsSuccess)
        .SelectMany(result => result.Data.Where(job => job.Status == JobStatus.CompletedSuccessfully).Select(job => job.Id));

    internal async Task<WorkspaceErasureSourcesPlanned> Build(Guid workspace, Guid erasure, CancellationToken token)
    {
        var tail = await store.EventLog.GetTailSequenceNumber();
        var observers = (await Observers.GetObservers(new() { EventStore = store.Name, Namespace = store.Namespace })).ToArray();
        var indexObserver = observers.SingleOrDefault(info => info.Id == WorkspaceSourceIndex.Id);
        if (!HasIndexCoverage(indexObserver, tail) || (await FailedPartitions(WorkspaceSourceIndex.Id)).Any(partition => !partition.IsResolved))
            throw new ErasureRefused(ErasureFailure.IndexBehind);

        var registered = EventOwnershipRules.EventTypes.Select(EventOwnershipRules.Id).ToHashSet(StringComparer.Ordinal);
        if (!registered.SetEquals(EventOwnershipRules.ById.Keys)) throw new ErasureRefused(ErasureFailure.UnclassifiedSource);

        var owners = await index.Owners(token);
        var sources = new Dictionary<string, List<(ulong Sequence, string Type, bool Owned)>>();
        await foreach (var entry in Read(store.EventLog, tail, null, token))
        {
            var source = entry.Context.EventSourceId.Value;
            var eventType = entry.Context.EventType.Id.Value;
            if (eventType == Redacted) continue;
            if (!EventOwnershipRules.ById.TryGetValue(eventType, out var rule)) throw new ErasureRefused(ErasureFailure.UnclassifiedSource);
            if (ErasureJournal.TryWorkspace(source, out _) || entry.Content is WorkspaceSourceRetired) continue;

            var attributed = SourceIndexStore.Workspaces(entry.Content, source).ToArray();
            if (!owners.TryGetValue(source, out var bound)) owners[source] = bound = [];
            bound.UnionWith(attributed);
            foreach (var binding in SourceIndexStore.Bindings(entry.Content, source))
            {
                if (!owners.TryGetValue(binding.Source, out var boundWorkspaces)) owners[binding.Source] = boundWorkspaces = [];
                boundWorkspaces.Add(binding.Workspace);
            }
            if (rule == EventOwnership.CarriesWorkspace && attributed.Length == 0)
                throw new ErasureRefused(ErasureFailure.UnclassifiedSource);

            if (!sources.TryGetValue(source, out var events)) sources[source] = events = [];
            events.Add((entry.Context.SequenceNumber.Value, eventType, attributed.Length == 1 && attributed[0] == workspace));
        }

        foreach (var id in SingleWorkspaceDerivations(new WorkspaceId(workspace)))
        {
            if (!owners.TryGetValue(id.Value, out var bound)) owners[id.Value] = bound = [];
            bound.Add(workspace);
        }

        var (work, typesBySource) = SelectSources(workspace, owners, sources);

        var repairs = observers.Where(info => info.EventSequenceId == store.EventLog.Id.Value)
            .Select(info => new { Info = info, Sources = typesBySource.Where(pair => info.EventTypes.Any(type => pair.Value.Contains(type.Id))).Select(pair => pair.Key).Order(StringComparer.Ordinal).ToArray() })
            .Where(entry => entry.Sources.Length != 0)
            .Select(entry => new ErasureRepair(entry.Info.Id, entry.Info.EventSequenceId, entry.Info.Type switch
            {
                ObserverType.Reactor => RepairKind.Reactor,
                ObserverType.Projection or ObserverType.Reducer => RepairKind.Projection,
                _ => throw new ErasureRefused(ErasureFailure.UnclassifiedSource)
            }, entry.Sources))
            .OrderBy(repair => repair.ObserverId, StringComparer.Ordinal).ToArray();
        var ordered = work.OrderBy(source => source.Id, StringComparer.Ordinal).ToArray();
        return new(erasure, ordered.Length, Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(ordered))), tail.Value, ordered, repairs);
    }

    static bool HasIndexCoverage(ObserverInformation? observer, EventSequenceNumber tail) =>
        observer is not null && new EventSequenceNumber(observer.LastHandledEventSequenceNumber).IsActualValue &&
        observer.LastHandledEventSequenceNumber >= tail.Value &&
        observer.EventTypes.Select(type => type.Id).ToHashSet(StringComparer.Ordinal).SetEquals(EventOwnershipRules.ById.Keys);

    internal static (List<ErasureSource> Sources, Dictionary<string, HashSet<string>> EventTypes) SelectSources(Guid workspace,
        Dictionary<string, HashSet<Guid>> owners, Dictionary<string, List<(ulong Sequence, string Type, bool Owned)>> sources)
    {
        var workspaceSource = workspace.ToString("D");
        var work = new List<ErasureSource>();
        var typesBySource = new Dictionary<string, HashSet<string>>();
        foreach (var (id, events) in sources)
        {
            var workspaceEvents = owners[id];
            if (!workspaceEvents.Contains(workspace)) continue;
            // A global event on an otherwise owned source must not be erased by a source-wide operation.
            var exclusive = workspaceEvents.Count == 1 && events.All(entry => EventOwnershipRules.ById[entry.Type] is not (EventOwnership.Global or EventOwnership.SharedMarket));
            if (id == workspaceSource && !exclusive) throw new ErasureRefused(ErasureFailure.UnclassifiedSource);
            var planned = events.Where(entry => entry.Type is not ("workspace-deleted" or "workspace-source-retired") &&
                (exclusive || (entry.Owned && EventOwnershipRules.ById[entry.Type] is EventOwnership.AttributableShared or EventOwnership.CarriesWorkspace))).ToArray();
            if (planned.Length == 0) continue;
            work.Add(new(id, events[0].Sequence, events[^1].Sequence, exclusive, [.. planned.Select(entry => entry.Sequence)]));
            typesBySource[id] = events.Select(entry => entry.Type).ToHashSet(StringComparer.Ordinal);
        }
        if (!typesBySource.ContainsKey(workspaceSource)) throw new ErasureRefused(ErasureFailure.UnclassifiedSource);

        return (work, typesBySource);
    }

    static IEnumerable<EventSourceId> SingleWorkspaceDerivations(WorkspaceId workspace)
    {
        yield return global::ForeverAtlas.Ledger.Reconciliation.ReconciliationId.For(workspace);
        yield return global::ForeverAtlas.Market.Deals.Preferences.DealPreferencesId.For(workspace);
        yield return global::ForeverAtlas.Market.Selling.Preferences.SellPreferencesId.For(workspace);
        yield return global::ForeverAtlas.Market.Sources.Preferences.PriceSourcePreferenceId.For(workspace);
        yield return global::ForeverAtlas.Inventory.Availability.AvailabilityPolicyId.For(workspace);
        yield return global::ForeverAtlas.Progression.Gear.UpgradeScales.UpgradeScaleBookId.For(workspace);
        yield return global::ForeverAtlas.Agenda.Instances.InstanceTrackerId.For(workspace);
    }

    internal Task<IEnumerable<FailedPartition>> FailedPartitions(string observer) =>
        Services.FailedPartitions.GetFailedPartitions(new()
        {
            EventStore = store.Name,
            Namespace = store.Namespace,
            ObserverId = observer
        });

    internal static async IAsyncEnumerable<AppendedEvent> Read(IEventSequence log, EventSequenceNumber tail, EventSourceId? source,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken token)
    {
        EventSequenceNumber? next = EventSequenceNumber.First;
        do
        {
            var page = await log.GetPage(new(next, PageSize, Until: tail, Filter: new(EventSourceId: source)), token);
            foreach (var entry in page.Events) yield return entry;
            next = page.Next;
        }
        while (next is not null);
    }
}

internal sealed class ErasureRefused(ErasureFailure reason) : Exception
{
    internal ErasureFailure Reason { get; } = reason;
}
