using System.Reactive.Disposables;
using ForeverAtlas.Agenda.Mailbox.Expiring;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.Availability.Listing;
using ForeverAtlas.Inventory.Reservations.Listing;
using ForeverAtlas.Workspaces;
using Workspace = ForeverAtlas.Workspaces.Workspace.Listing.Workspace;

namespace ForeverAtlas.Inventory.Holdings;

/// <summary>Shares a bounded number of account snapshots between screen reads, not command decisions.</summary>
public sealed class AccountSnapshots(TimeProvider clock) : IDisposable
{
    const int Capacity = 4;
    static readonly TimeSpan _maxAge = TimeSpan.FromSeconds(30);
    readonly List<(WorkspaceId WorkspaceId, Entry Entry)> _recent = [];
    readonly CompositeDisposable _subscriptions = new();
    bool _watching;

    public async Task<AccountSnapshot> Read(WorkspaceId workspaceId, IReadModels models)
    {
        if (workspaceId is null || workspaceId == WorkspaceId.NotSet)
            return new([], [], [], clock.GetUtcNow());

        Entry entry;
        lock (_recent)
        {
            if (!_watching) WatchInputs(models);
            var now = clock.GetUtcNow();
            var index = _recent.FindIndex(item => item.WorkspaceId == workspaceId);
            var current = index < 0 ? null : _recent[index].Entry;
            entry = current is not null && now >= current.CreatedAt && now <= current.FreshUntil
                ? current : new(now, Load(workspaceId, models));
            if (index >= 0) _recent.RemoveAt(index);
            _recent.Add((workspaceId, entry));
            if (_recent.Count > Capacity) _recent.RemoveAt(0);
        }

        try
        {
            return (await entry.Snapshot()) with { Now = clock.GetUtcNow() };
        }
        catch
        {
            lock (_recent) _recent.Remove((workspaceId, entry));
            throw;
        }
    }

    public void Dispose() => _subscriptions.Dispose();

    async Task<SnapshotWithExpiry> Load(WorkspaceId workspaceId, IReadModels models)
    {
        var snapshot = await AccountSnapshot.Load(workspaceId, models, clock);
        var cutoff = snapshot.Now + _maxAge;
        foreach (var holding in snapshot.Holdings)
        {
            if (holding.Knowledge == Knowledge.Known && holding.ObservedAt is { } at &&
                at < cutoff.AddDays(-Knowledge.StaleAfterDays))
                cutoff = at.AddDays(Knowledge.StaleAfterDays);
        }
        return new(snapshot, cutoff);
    }

    void WatchInputs(IReadModels models)
    {
        Watch<CharacterDetail>(models, row => row.WorkspaceId);
        Watch<ItemReserve>(models, row => row.WorkspaceId);
        Watch<WorkspaceAvailabilityPolicy>(models, row => row.WorkspaceId);
        Watch<CharacterObservedMail>(models, row => row.WorkspaceId);
        Watch<Workspace>(models, row => row.Id);
        _watching = true;
    }

    void Watch<T>(IReadModels models, Func<T, WorkspaceId> workspaceOf) where T : class =>
        _subscriptions.Add(models.Watch<T>().Subscribe(change => Invalidate(change.Removed || change.ReadModel is null
            ? null : workspaceOf(change.ReadModel)), _ => Invalidate(null)));

    void Invalidate(WorkspaceId? workspaceId)
    {
        lock (_recent)
        {
            // Removed reducer rows have no payload from which to recover their workspace.
            if (workspaceId is null) _recent.Clear();
            else _recent.RemoveAll(item => item.WorkspaceId == workspaceId);
        }
    }

    sealed record SnapshotWithExpiry(AccountSnapshot Snapshot, DateTimeOffset FreshUntil);

    sealed record Entry(DateTimeOffset CreatedAt, Task<SnapshotWithExpiry> Pending)
    {
        public DateTimeOffset FreshUntil => Pending.IsCompletedSuccessfully ? Pending.Result.FreshUntil : CreatedAt + _maxAge;
        public async Task<AccountSnapshot> Snapshot() => (await Pending).Snapshot;
    }
}
