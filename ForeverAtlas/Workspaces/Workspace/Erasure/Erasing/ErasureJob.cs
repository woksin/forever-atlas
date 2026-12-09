using Cratis.Chronicle;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.EventSequences;
using Cratis.Chronicle.Jobs;
using System.Collections.Concurrent;
using ForeverAtlas.Workspaces.Workspace.Erasure.Status;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Workspaces.Workspace.Erasure.Erasing;

internal sealed class ErasureJob(IEventStore store, ErasureJournal journal, ErasurePlan planner, ErasureStores stores, TimeProvider clock,
    ConnectorErasureCredentials credentials)
{
    static readonly ErasureResidual[] _retained =
    [
        ErasureResidual.ChronicleRedactionMarkers, ErasureResidual.SharedMarketObservations, ErasureResidual.UnresolvedSharedKeys,
        ErasureResidual.BackupsAndSnapshots, ErasureResidual.DownloadedExportsAndBundles, ErasureResidual.ConnectorFiles,
        ErasureResidual.ConnectorWtfBackups, ErasureResidual.CrashReportsAndLogs, ErasureResidual.SqliteFreePagesAndWal
    ];

    // Retry state is per process: a restart retries at once, then backs off again. The journal stays the source of truth.
    static readonly ConcurrentDictionary<Guid, (int Attempts, DateTimeOffset NextAttempt)> _backoff = new();
    static readonly ConcurrentDictionary<Guid, (int Attempts, DateTimeOffset NextAttempt)> _digestBackoff = new();
    internal const int MaximumAttempts = 12;
    static readonly TimeSpan _firstDelay = TimeSpan.FromSeconds(5);
    static readonly TimeSpan _longestDelay = TimeSpan.FromMinutes(10);

    internal static TimeSpan DelayAfter(int attempts) =>
        TimeSpan.FromTicks(Math.Min(_longestDelay.Ticks, _firstDelay.Ticks * (1L << Math.Min(attempts - 1, 20))));

    internal async Task Resume(Guid workspace, CancellationToken token)
    {
        var entries = await journal.Read(workspace);
        var job = WorkspaceErasureStatus.From(entries);
        if (job is { NeedsConnectorDigestRemoval: true }) await RepairConnectorDigest(workspace, job.ErasureId);
        if (job is not { IsTerminal: false })
        {
            _backoff.TryRemove(workspace, out _);
            return;
        }
        if (_backoff.TryGetValue(workspace, out var backoff) && backoff.NextAttempt > clock.GetUtcNow()) return;

        var stage = job.Stage;
        var started = entries.OfType<WorkspaceErasureRedactionStarted>().Any(start => start.ErasureId == job.ErasureId);
        try
        {
            var plan = entries.OfType<WorkspaceErasureSourcesPlanned>().LastOrDefault(entry => entry.ErasureId == job.ErasureId);
            if (plan is null || (!started && entries.LastOrDefault() is WorkspaceErasureRetryRequested))
            {
                plan = await PlanWhenIndexed(workspace, job.ErasureId, token);
                await journal.Append(workspace, plan);
            }
            stage = ErasureStage.Planned;
            await GuardPlan(workspace, plan, token);
            await Seal(workspace, plan, token);
            if (!started)
            {
                var check = await PlanWhenIndexed(workspace, job.ErasureId, token);
                if (check.PlanDigest != plan.PlanDigest || !RepairsMatch(plan.Repairs, check.Repairs))
                    throw new ErasureRefused(ErasureFailure.PlanChanged);
            }
            var residuals = _retained.ToDictionary(category => category, _ => 1);
            stage = ErasureStage.Redacting;
            // Journal each stage once per erasure; a retried pass must not grow the journal.
            if (!started) await journal.Append(workspace, new WorkspaceErasureRedactionStarted(job.ErasureId));
            started = true;
            await Redact(workspace, plan, token);
            if (!entries.OfType<WorkspaceErasureRedactionSubmitted>().Any(entry => entry.ErasureId == job.ErasureId))
                await journal.Append(workspace, new WorkspaceErasureRedactionSubmitted(job.ErasureId, plan.SourceCount));
            stage = ErasureStage.Repairing;
            await Repair(plan, token);
            stage = ErasureStage.Verifying;
            if (!entries.OfType<WorkspaceErasureVerificationStarted>().Any(entry => entry.ErasureId == job.ErasureId))
                await journal.Append(workspace, new WorkspaceErasureVerificationStarted(job.ErasureId));
            await stores.PurgeAndVerify(workspace, plan, residuals, token);
            await VerifyPartitions(plan, residuals, token);
            var redacted = await ReadBack(workspace, plan, token);
            // Personal events that are still readable are not a residual: completion needs a positive read-back.
            if (redacted != plan.SourceCount)
            {
                await Retry(workspace, job.ErasureId, stage);
                return;
            }
            await journal.Append(workspace, new WorkspaceErasureVerified(job.ErasureId, redacted, residuals));
            await journal.Append(workspace, new WorkspaceErasureCompleted(job.ErasureId, clock.GetUtcNow(), [.. residuals.Keys], job.ConnectorCleanup));
            _backoff.TryRemove(workspace, out _);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { throw; }
        catch (Exception error)
        {
            // Missing evidence isn't a residual. Leave the durable plan pending so the worker
            // can reissue the whole repair set on the next pass, including after restart.
            if (stage is ErasureStage.Repairing or ErasureStage.Verifying ||
                (started && error is not ErasureRefused { Reason: ErasureFailure.PlanChanged }))
            {
                await Retry(workspace, job.ErasureId, stage);
                return;
            }
            _backoff.TryRemove(workspace, out _);
            await journal.Append(workspace, new WorkspaceErasureFailed(job.ErasureId, stage,
                error is ErasureRefused refused ? refused.Reason : ErasureFailure.OperationFailed));
        }
    }

    // This repair is independent of server erasure and runs even after that job reaches a terminal stage.
    async Task RepairConnectorDigest(Guid workspace, Guid erasure)
    {
        var now = clock.GetUtcNow();
        if (_digestBackoff.TryGetValue(workspace, out var backoff) && backoff.NextAttempt > now) return;
        var attempts = Math.Min(backoff.Attempts + 1, MaximumAttempts);
        _digestBackoff[workspace] = (attempts, now + DelayAfter(attempts));
        if (!credentials.Revoke(workspace)) return;
        await journal.Append(workspace, new ConnectorCleanupCredentialRemoved(erasure));
        _digestBackoff.TryRemove(workspace, out _);
    }

    // Back off a retryable pass; after the cap, stop in a failed state the owner can retry (WorkspaceErasureRetryRequested).
    async Task Retry(Guid workspace, Guid erasure, ErasureStage stage)
    {
        var attempts = _backoff.TryGetValue(workspace, out var previous) ? previous.Attempts + 1 : 1;
        if (attempts >= MaximumAttempts)
        {
            _backoff.TryRemove(workspace, out _);
            await journal.Append(workspace, new WorkspaceErasureFailed(erasure, stage, ErasureFailure.OperationFailed));
            return;
        }
        _backoff[workspace] = (attempts, clock.GetUtcNow() + DelayAfter(attempts));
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

    async Task GuardPlan(Guid workspace, WorkspaceErasureSourcesPlanned plan, CancellationToken token)
    {
        foreach (var source in plan.Sources)
        {
            var sequences = source.SequencesToRedact.ToHashSet();
            var tail = await store.EventLog.GetTailSequenceNumber(source.Id);
            await foreach (var entry in ErasurePlan.Read(store.EventLog, tail, source.Id, token))
            {
                var type = entry.Context.EventType.Id.Value;
                var planned = sequences.Remove(entry.Context.SequenceNumber.Value);
                if (type == ErasurePlan.Redacted || MayRedact(type)) continue;
                if (planned || (source.Exclusive && !IsRetirementBarrier(workspace, source, type)))
                    throw new ErasureRefused(ErasureFailure.PlanChanged);
            }
            if (sequences.Count != 0) throw new ErasureRefused(ErasureFailure.OperationFailed);
        }
    }

    static bool MayRedact(string type) => type is not ("workspace-deleted" or "workspace-source-retired") &&
        EventOwnershipRules.ById.TryGetValue(type, out var ownership) && ownership is not (EventOwnership.Global or EventOwnership.SharedMarket);

    async Task Seal(Guid workspace, WorkspaceErasureSourcesPlanned plan, CancellationToken token)
    {
        foreach (var source in plan.Sources.Where(source => source.Exclusive))
        {
            token.ThrowIfCancellationRequested();
            await SealSource(workspace, plan.ErasureId, source);
        }
    }

    internal async Task SealSource(Guid workspace, Guid erasure, ErasureSource source)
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

    async Task Redact(Guid workspace, WorkspaceErasureSourcesPlanned plan, CancellationToken token)
    {
        foreach (var sequence in plan.Sources.SelectMany(source => source.SequencesToRedact))
        {
            token.ThrowIfCancellationRequested();
            try { await store.EventLog.Redact(new EventSequenceNumber(sequence), "workspace-erased"); }
            catch when (!token.IsCancellationRequested) { /* Read-back determines what actually remains. */ }
        }
        for (var pass = 0; pass < 30; pass++)
        {
            try { if (await ReadBack(workspace, plan, token) == plan.SourceCount) return; }
            catch when (!token.IsCancellationRequested) { }
            await Task.Delay(TimeSpan.FromSeconds(1), clock, token);
        }
    }

    async Task Repair(WorkspaceErasureSourcesPlanned plan, CancellationToken token)
    {
        var jobs = new HashSet<Guid>();
        var completed = new ConcurrentDictionary<Guid, byte>();
        // Successful jobs may be removed from the job list. Listen before issuing replay and also poll.
        using var notifications = planner.SuccessfulReplays().Subscribe(id => completed.TryAdd(id, 0), _ => { });
        foreach (var repair in plan.Repairs)
        {
            token.ThrowIfCancellationRequested();
            if (repair.Kind == RepairKind.Projection)
                jobs.Add(await ReplayProjection(repair));
            else
                await ReplayReactor(repair, token);
        }

        for (var pass = 0; jobs.Count > 0 && pass < 30; pass++)
        {
            token.ThrowIfCancellationRequested();
            jobs.RemoveWhere(completed.ContainsKey);
            if (jobs.Count == 0) break;
            foreach (var job in await store.Jobs.GetJobs())
                if (job.Status == JobStatus.CompletedSuccessfully) jobs.Remove(job.Id.Value);
            if (jobs.Count != 0) await Task.Delay(TimeSpan.FromSeconds(1), clock, token);
        }
        jobs.RemoveWhere(completed.ContainsKey);
        if (jobs.Count != 0) throw new ErasureRefused(ErasureFailure.OperationFailed);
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

    async Task ReplayReactor(ErasureRepair repair, CancellationToken token)
    {
        foreach (var source in repair.Sources)
        {
            token.ThrowIfCancellationRequested();
            await planner.Observers.ReplayPartition(new()
            {
                EventStore = store.Name, Namespace = store.Namespace, ObserverId = repair.ObserverId, EventSequenceId = repair.EventSequenceId, Partition = source
            });
        }
    }

    async Task VerifyPartitions(WorkspaceErasureSourcesPlanned plan, Dictionary<ErasureResidual, int> residuals, CancellationToken token)
    {
        foreach (var repair in plan.Repairs)
        {
            token.ThrowIfCancellationRequested();
            foreach (var partition in await planner.FailedPartitions(repair.ObserverId))
                if (!partition.IsResolved && (repair.Kind == RepairKind.Projection || repair.Sources.Contains(partition.Partition)))
                    Add(residuals, ErasureResidual.FailedObserverPartitions);
        }
    }

    async Task<int> ReadBack(Guid workspace, WorkspaceErasureSourcesPlanned plan, CancellationToken token)
    {
        var good = 0;
        foreach (var source in plan.Sources)
            if (await SourceIsRedacted(workspace, source, token)) good++;
        return good;
    }

    async Task<bool> SourceIsRedacted(Guid workspace, ErasureSource source, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var numbers = source.SequencesToRedact.ToHashSet();
        var correct = true;
        var barrierSeen = false;
        var tail = await store.EventLog.GetTailSequenceNumber(source.Id);
        await foreach (var entry in ErasurePlan.Read(store.EventLog, tail, source.Id, token))
        {
            var planned = numbers.Remove(entry.Context.SequenceNumber.Value);
            var type = entry.Context.EventType.Id.Value;
            if (type == ErasurePlan.Redacted) continue;
            var barrier = IsRetirementBarrier(workspace, source, type);
            barrierSeen |= barrier;
            if (planned || (source.Exclusive && !barrier)) correct = false;
        }
        if (numbers.Count != 0) throw new ErasureRefused(ErasureFailure.OperationFailed);
        if ((source.Exclusive || source.Id == workspace.ToString("D")) && !barrierSeen)
            throw new ErasureRefused(ErasureFailure.SourceNotSealed);
        if (source.Exclusive && !await store.EventLog.IsStreamCompleted(ClosedStreamScope.ForEventSource(source.Id)))
            throw new ErasureRefused(ErasureFailure.SourceNotSealed);
        return correct;
    }

    static bool IsRetirementBarrier(Guid workspace, ErasureSource source, string type) =>
        type == (source.Id == workspace.ToString("D") ? "workspace-deleted" : "workspace-source-retired");

    internal static void Add(Dictionary<ErasureResidual, int> residuals, ErasureResidual category) =>
        residuals[category] = residuals.GetValueOrDefault(category) + 1;
}
