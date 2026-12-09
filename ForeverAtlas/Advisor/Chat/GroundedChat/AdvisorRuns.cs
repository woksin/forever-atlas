using System.Threading.RateLimiting;
using ForeverAtlas.Advisor.Chat.Evidence;
using ForeverAtlas.Advisor.Providers.Configuration;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Advisor.Chat.GroundedChat;

internal sealed record AdvisorPreview(Guid Id, WorkspaceId WorkspaceId, Guid Revision, DateTimeOffset ExpiresAt,
    string Question, EvidenceItem[] Evidence, string ProviderInput);

internal sealed class AdvisorRuns : IDisposable
{
    const int MaxPendingPreviews = 16;
    const int MaxPreviewsPerWorkspace = 12;
    readonly PartitionedRateLimiter<(WorkspaceId Workspace, bool Paid)> _rate = PartitionedRateLimiter.Create<(WorkspaceId Workspace, bool Paid), (WorkspaceId, bool)>(
        request => RateLimitPartition.GetTokenBucketLimiter((request.Workspace, request.Paid), key => new()
        {
            TokenLimit = key.Item2 ? 6 : 12, TokensPerPeriod = key.Item2 ? 1 : 3, ReplenishmentPeriod = TimeSpan.FromSeconds(10),
            QueueLimit = 0, AutoReplenishment = true
        }));
    readonly Lock _gate = new();
    readonly Dictionary<Guid, AdvisorPreview> _previews = [];
    readonly Dictionary<WorkspaceId, Guid> _awaitingProjection = [];
    readonly Dictionary<WorkspaceId, Send> _activeSends = [];
    readonly TimeProvider _clock;
    readonly ITimer _purge;

    public AdvisorRuns(TimeProvider clock)
    {
        _clock = clock;
        var interval = TimeSpan.FromSeconds(15);
        _purge = clock.CreateTimer(_ => PurgeExpired(), null, interval, interval);
    }

    public bool IsCurrent(WorkspaceId workspaceId, AiProviderSettings? settings)
    {
        lock (_gate)
        {
            if (!_awaitingProjection.TryGetValue(workspaceId, out var revision)) return true;
            return settings?.Revision == revision && _awaitingProjection.Remove(workspaceId);
        }
    }

    public bool IsAwaitingProjection(WorkspaceId workspaceId)
    {
        lock (_gate) return _awaitingProjection.ContainsKey(workspaceId);
    }

    public void SettingsChanged(WorkspaceId workspaceId, Guid revision)
    {
        lock (_gate)
        {
            _awaitingProjection[workspaceId] = revision;
            RemovePreviews(preview => preview.WorkspaceId == workspaceId);
            if (_activeSends.TryGetValue(workspaceId, out var send)) send.Cancel();
        }
    }

    public AdvisorPreview? Add(WorkspaceId workspaceId, Guid revision, string question, EvidenceItem[] evidence, string providerInput)
    {
        var now = _clock.GetUtcNow();
        var preview = new AdvisorPreview(Guid.NewGuid(), workspaceId, revision, now.AddMinutes(2), question, evidence, providerInput);
        lock (_gate)
        {
            if (_awaitingProjection.ContainsKey(workspaceId)) return null;
            RemovePreviews(value => value.ExpiresAt <= now);
            var local = _previews.Values.Where(value => value.WorkspaceId == workspaceId).ToArray();
            if (local.Length >= MaxPreviewsPerWorkspace || _previews.Count >= MaxPendingPreviews)
            {
                if (local.MinBy(value => value.ExpiresAt) is not { } oldest) return null;
                _previews.Remove(oldest.Id);
            }
            _previews.Add(preview.Id, preview);
            return preview;
        }
    }

    public Send? Consume(Guid id, WorkspaceId workspaceId, Guid revision, CancellationToken requestAborted)
    {
        lock (_gate)
        {
            if (_awaitingProjection.ContainsKey(workspaceId) || _activeSends.ContainsKey(workspaceId)) return null;
            if (!_previews.TryGetValue(id, out var preview) || preview.WorkspaceId != workspaceId) return null;
            _previews.Remove(id);
            if (preview.Revision != revision || preview.ExpiresAt <= _clock.GetUtcNow()) return null;
            var send = new Send(this, preview, requestAborted);
            _activeSends.Add(workspaceId, send);
            return send;
        }
    }

    public bool TryAcquire(WorkspaceId workspace, bool paid)
    {
        using var lease = _rate.AttemptAcquire((workspace, paid));
        return lease.IsAcquired;
    }

    public void Dispose()
    {
        _purge.Dispose();
        _rate.Dispose();
    }

    void PurgeExpired()
    {
        var now = _clock.GetUtcNow();
        lock (_gate) RemovePreviews(preview => preview.ExpiresAt <= now);
    }

    void RemovePreviews(Func<AdvisorPreview, bool> remove)
    {
        foreach (var pair in _previews.Where(pair => remove(pair.Value)).ToArray()) _previews.Remove(pair.Key);
    }

    internal sealed class Send(AdvisorRuns owner, AdvisorPreview preview, CancellationToken requestAborted) : IAsyncDisposable
    {
        readonly CancellationTokenSource _cancellation = CancellationTokenSource.CreateLinkedTokenSource(requestAborted);
        Task? _cancelling;

        public AdvisorPreview Preview { get; } = preview;
        public CancellationToken Token => _cancellation.Token;

        // Called under the owner's lock. Mark cancelled immediately, but run callbacks outside the lock.
        internal void Cancel() => _cancelling ??= _cancellation.CancelAsync();

        public async ValueTask DisposeAsync()
        {
            lock (owner._gate) owner._activeSends.Remove(Preview.WorkspaceId);
            try
            {
                if (_cancelling is { } cancelling) await cancelling;
            }
            finally { _cancellation.Dispose(); }
        }
    }
}
