using ForeverAtlas.Advisor.Chat.Evidence;
using ForeverAtlas.Advisor.Providers.Configuration;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Advisor.Chat.GroundedChat;

internal sealed record AdvisorPreview(Guid Id, WorkspaceId WorkspaceId, Guid Revision, DateTimeOffset ExpiresAt,
    string Question, EvidenceItem[] Evidence, string ProviderInput);

internal sealed class AdvisorRuns : IDisposable
{
    const int MaxPendingPreviews = 16;
    readonly Dictionary<Guid, AdvisorPreview> _previews = [];
    // Revision expectations are only accessed while the loopback advisor request gate is held.
    readonly Dictionary<WorkspaceId, Guid> _awaitingProjection = [];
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
        if (!_awaitingProjection.TryGetValue(workspaceId, out var revision)) return true;
        return settings?.Revision == revision && _awaitingProjection.Remove(workspaceId);
    }

    public void SettingsChanged(WorkspaceId workspaceId, Guid revision)
    {
        _awaitingProjection[workspaceId] = revision;
        lock (_previews) RemovePreviews(preview => preview.WorkspaceId == workspaceId);
    }

    public AdvisorPreview Add(WorkspaceId workspaceId, Guid revision, string question, EvidenceItem[] evidence, string providerInput)
    {
        var now = _clock.GetUtcNow();
        var preview = new AdvisorPreview(Guid.NewGuid(), workspaceId, revision, now.AddMinutes(2), question, evidence, providerInput);
        lock (_previews)
        {
            RemovePreviews(value => value.ExpiresAt <= now);
            if (_previews.Count >= MaxPendingPreviews) _previews.Remove(_previews.MinBy(pair => pair.Value.ExpiresAt).Key);
            _previews.Add(preview.Id, preview);
        }

        return preview;
    }

    public AdvisorPreview? Consume(Guid id, WorkspaceId workspaceId, Guid revision)
    {
        lock (_previews)
            return _previews.TryGetValue(id, out var preview) && preview.WorkspaceId == workspaceId &&
                _previews.Remove(id) && preview.Revision == revision && preview.ExpiresAt > _clock.GetUtcNow() ? preview : null;
    }

    public void Dispose() => _purge.Dispose();

    void PurgeExpired()
    {
        var now = _clock.GetUtcNow();
        lock (_previews) RemovePreviews(preview => preview.ExpiresAt <= now);
    }

    void RemovePreviews(Func<AdvisorPreview, bool> remove)
    {
        foreach (var pair in _previews.Where(pair => remove(pair.Value)).ToArray()) _previews.Remove(pair.Key);
    }
}
