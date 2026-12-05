using Cratis.Chronicle;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.EventSequences;
using Cratis.Chronicle.Jobs;
using System.Collections.Concurrent;
using ForeverAtlas.Workspaces.Workspace.Erasure.Status;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Workspaces.Workspace.Erasure.Erasing;

internal sealed class ErasureJob(IEventStore store, ErasureJournal journal, ErasurePlan planner, ErasureStores stores, TimeProvider clock)
{
    static readonly ErasureResidual[] _retained =
    [
        ErasureResidual.ChronicleRedactionMarkers, ErasureResidual.SharedMarketObservations, ErasureResidual.UnresolvedSharedKeys,
        ErasureResidual.BackupsAndSnapshots, ErasureResidual.DownloadedExportsAndBundles, ErasureResidual.ConnectorFiles,
        ErasureResidual.ConnectorWtfBackups, ErasureResidual.CrashReportsAndLogs, ErasureResidual.SqliteFreePagesAndWal
    ];

    internal async Task Resume(Guid workspace, CancellationToken token)
    {
        var entries = await journal.Read(workspace);
        if (WorkspaceErasureStatus.From(entries) is not { IsTerminal: false } job) return;

        var stage = job.Stage;
        try
        {
            var plan = entries.OfType<WorkspaceErasureSourcesPlanned>().LastOrDefault(entry => entry.ErasureId == job.ErasureId);
            var started = entries.OfType<WorkspaceErasureRedactionStarted>().Any(start => start.ErasureId == job.ErasureId);
            if (plan is null || (!started && entries.LastOrDefault() is WorkspaceErasureRetryRequested))
            {
                plan = await PlanWhenIndexed(workspace, job.ErasureId, token);
                await journal.Append(workspace, plan);
            }
            stage = ErasureStage.Planned;
            await Seal(workspace, plan, token);
            if (!started)
            {
                var check = await PlanWhenIndexed(workspace, job.ErasureId, token);
                if (check.PlanDigest != plan.PlanDigest || !RepairsMatch(plan.Repairs, check.Repairs))
                    throw new ErasureRefused(ErasureFailure.PlanChanged);
            }
            var residuals = _retained.ToDictionary(category => category, _ => 1);
            stage = ErasureStage.Redacting;
            await journal.Append(workspace, new WorkspaceErasureRedactionStarted(job.ErasureId));
            await Redact(workspace, plan, residuals, token);
            await journal.Append(workspace, new WorkspaceErasureRedactionSubmitted(job.ErasureId, plan.SourceCount));
            stage = ErasureStage.Repairing;
            await Repair(plan, residuals, token);
            stage = ErasureStage.Verifying;
            await journal.Append(workspace, new WorkspaceErasureVerificationStarted(job.ErasureId));
            await stores.PurgeAndVerify(workspace, plan, residuals, token);
            await VerifyPartitions(plan, residuals, token);
            var redacted = 0;
            try { redacted = await ReadBack(workspace, plan, token); }
            catch when (!token.IsCancellationRequested) { }
            var remaining = plan.SourceCount - redacted;
            if (remaining != 0) residuals[ErasureResidual.UnredactedEvents] = remaining;
            await journal.Append(workspace, new WorkspaceErasureVerified(job.ErasureId, redacted, residuals));
            await journal.Append(workspace, new WorkspaceErasureCompleted(job.ErasureId, clock.GetUtcNow(), [.. residuals.Keys], job.ConnectorCleanup));
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { throw; }
        catch (Exception error)
        {
            await journal.Append(workspace, new WorkspaceErasureFailed(job.ErasureId, stage,
                error is ErasureRefused refused ? refused.Reason : ErasureFailure.OperationFailed));
        }
    }

    internal static bool RepairsMatch(ErasureRepair[] planned, ErasureRepair[] current) => planned.Length == current.Length &&
        planned.Zip(current).All(pair => pair.First.ObserverId == pair.Second.ObserverId && pair.First.Kind == pair.Second.Kind &&
            pair.First.EventSequenceId == pair.Second.EventSequenceId && pair.First.Sources.SequenceEqual(pair.Second.Sources));

    async Task<WorkspaceErasureSourcesPlanned> PlanWhenIndexed(Guid workspace, Guid id, CancellationToken token)
    {
        for (var pass = 0; ; pass++)
        {
            try { return await planner.Build(workspace, id, token); }
            catch (ErasureRefused refused) when (refused.Reason == ErasureFailure.IndexBehind && pass < 29)
            {
                await Task.Delay(TimeSpan.FromSeconds(1), clock, token);
            }
        }
    }

    async Task Seal(Guid workspace, WorkspaceErasureSourcesPlanned plan, CancellationToken token)
    {
        foreach (var source in plan.Sources.Where(source => source.Exclusive))
        {
            token.ThrowIfCancellationRequested();
            await SealSource(workspace, plan.ErasureId, source);
        }
    }

    async Task SealSource(Guid workspace, Guid erasure, ErasureSource source)
    {
        var scope = ClosedStreamScope.ForEventSource(source.Id);
        var tail = await store.EventLog.GetTailSequenceNumber(source.Id);
        var root = source.Id == workspace.ToString("D");
        var closed = await store.EventLog.IsStreamCompleted(scope);
        if (!root && tail.Value == source.LastSequence && !closed)
        {
            var marker = new WorkspaceSourceRetired(workspace, erasure);
            if (!(await store.EventLog.Append(source.Id, marker, concurrencyScope: new(tail, source.Id))).IsSuccess)
                throw new ErasureRefused(ErasureFailure.PlanChanged);
            tail = await store.EventLog.GetTailSequenceNumber(source.Id);
        }
        if (tail.Value != source.LastSequence && (root || !await HasOnlyRetirementAfterPlan(source, erasure)))
            throw new ErasureRefused(ErasureFailure.PlanChanged);
        if (!closed) await store.EventLog.CompleteStream(scope, tail);
        if (!await store.EventLog.IsStreamCompleted(scope)) throw new ErasureRefused(ErasureFailure.SourceNotSealed);
    }

    async Task<bool> HasOnlyRetirementAfterPlan(ErasureSource source, Guid erasure)
    {
        var later = await store.EventLog.GetFromSequenceNumber(source.LastSequence + 1, source.Id);
        return later.Count == 1 && later[0].Content is WorkspaceSourceRetired marker && marker.ErasureId == erasure;
    }

    async Task Redact(Guid workspace, WorkspaceErasureSourcesPlanned plan, Dictionary<ErasureResidual, int> residuals, CancellationToken token)
    {
        foreach (var source in plan.Sources)
        {
            token.ThrowIfCancellationRequested();
            try
            {
                if (source.Exclusive && source.Id != workspace.ToString("D"))
                {
                    var types = EventOwnershipRules.EventTypes.Where(type => EventOwnershipRules.Id(type) != "workspace-source-retired").ToArray();
                    await store.EventLog.Redact(new EventSourceId(source.Id), "workspace-erased", types);
                }
                else
                    foreach (var sequence in source.SequencesToRedact)
                    {
                        token.ThrowIfCancellationRequested();
                        await store.EventLog.Redact(new EventSequenceNumber(sequence), "workspace-erased");
                    }
            }
            catch when (!token.IsCancellationRequested) { Add(residuals, ErasureResidual.UnredactedEvents); }
        }
        for (var pass = 0; pass < 30; pass++)
        {
            try { if (await ReadBack(workspace, plan, token) == plan.SourceCount) return; }
            catch when (!token.IsCancellationRequested) { }
            await Task.Delay(TimeSpan.FromSeconds(1), clock, token);
        }
    }

    async Task Repair(WorkspaceErasureSourcesPlanned plan, Dictionary<ErasureResidual, int> residuals, CancellationToken token)
    {
        var jobs = new HashSet<Guid>();
        var completed = new ConcurrentDictionary<Guid, byte>();
        // Successful jobs may be removed from the job list. Listen before issuing replay and also poll.
        using var notifications = planner.SuccessfulReplays().Subscribe(id => completed.TryAdd(id, 0), _ => { });
        foreach (var repair in plan.Repairs)
        {
            token.ThrowIfCancellationRequested();
            try
            {
                if (repair.Kind == RepairKind.Projection)
                    jobs.Add(await ReplayProjection(repair));
                else
                    await ReplayReactor(repair, residuals, token);
            }
            catch when (!token.IsCancellationRequested)
            {
                Add(residuals, repair.Kind == RepairKind.Projection ? ErasureResidual.ProjectionReplayUnverified : ErasureResidual.ReactorRepairUnverified);
            }
        }

        for (var pass = 0; jobs.Count > 0 && pass < 30; pass++)
        {
            token.ThrowIfCancellationRequested();
            jobs.RemoveWhere(completed.ContainsKey);
            if (jobs.Count == 0) break;
            try
            {
                foreach (var job in await store.Jobs.GetJobs())
                    if (job.Status == JobStatus.CompletedSuccessfully) jobs.Remove(job.Id.Value);
            }
            catch when (!token.IsCancellationRequested) { break; }
            if (jobs.Count != 0) await Task.Delay(TimeSpan.FromSeconds(1), clock, token);
        }
        jobs.RemoveWhere(completed.ContainsKey);
        foreach (var _ in jobs) Add(residuals, ErasureResidual.ProjectionReplayUnverified);
    }

    async Task<Guid> ReplayProjection(ErasureRepair repair)
    {
        var result = await planner.Observers.Replay(new()
        {
            EventStore = store.Name, Namespace = store.Namespace, ObserverId = repair.ObserverId, EventSequenceId = repair.EventSequenceId
        });
        if (!Guid.TryParse(result.JobId, out var job) || job == Guid.Empty)
            throw new InvalidOperationException("Chronicle replay returned no job ID.");
        return job;
    }

    async Task ReplayReactor(ErasureRepair repair, Dictionary<ErasureResidual, int> residuals, CancellationToken token)
    {
        foreach (var source in repair.Sources)
        {
            token.ThrowIfCancellationRequested();
            try
            {
                await planner.Observers.ReplayPartition(new()
                {
                    EventStore = store.Name, Namespace = store.Namespace, ObserverId = repair.ObserverId, EventSequenceId = repair.EventSequenceId, Partition = source
                });
            }
            catch when (!token.IsCancellationRequested) { Add(residuals, ErasureResidual.ReactorRepairUnverified); }
        }
    }

    async Task VerifyPartitions(WorkspaceErasureSourcesPlanned plan, Dictionary<ErasureResidual, int> residuals, CancellationToken token)
    {
        foreach (var repair in plan.Repairs)
        {
            token.ThrowIfCancellationRequested();
            try
            {
                foreach (var partition in await planner.FailedPartitions(repair.ObserverId))
                    if (!partition.IsResolved) Add(residuals, ErasureResidual.FailedObserverPartitions);
            }
            catch when (!token.IsCancellationRequested) { Add(residuals, ErasureResidual.FailedObserverPartitions); }
        }
    }

    async Task<int> ReadBack(Guid workspace, WorkspaceErasureSourcesPlanned plan, CancellationToken token)
    {
        var good = 0;
        foreach (var source in plan.Sources)
        {
            token.ThrowIfCancellationRequested();
            var numbers = source.SequencesToRedact.ToHashSet();
            var correct = true;
            var tail = await store.EventLog.GetTailSequenceNumber(source.Id);
            await foreach (var entry in ErasurePlan.Read(store.EventLog, tail, source.Id, token))
            {
                var planned = numbers.Remove(entry.Context.SequenceNumber.Value);
                var type = entry.Context.EventType.Id.Value;
                if (type == ErasurePlan.Redacted) continue;
                if (planned || (source.Exclusive && !IsRetirementBarrier(workspace, source, type))) correct = false;
            }
            if (correct && numbers.Count == 0) good++;
        }
        return good;
    }

    static bool IsRetirementBarrier(Guid workspace, ErasureSource source, string type) =>
        type == (source.Id == workspace.ToString("D") ? "workspace-deleted" : "workspace-source-retired");

    internal static void Add(Dictionary<ErasureResidual, int> residuals, ErasureResidual category) =>
        residuals[category] = residuals.GetValueOrDefault(category) + 1;
}
