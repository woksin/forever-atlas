using System.Collections.Concurrent;
using System.Linq.Expressions;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.ReadModels;

namespace ForeverAtlas.Specs.Infrastructure;

/// <summary>Supplies already-materialized rows for specs of read consumers, not projection folds.</summary>
internal sealed class InMemoryReadModels : IReadModels
{
    readonly ConcurrentDictionary<Type, object> _collections = new();
    readonly ConcurrentDictionary<(Type Model, ReadModelKey Key), object> _keyed = new();

    public IMaterializedReadModels Materialized => throw new NotSupportedException();

    public void SetRows<T>(params T[] rows) => Collection<T>().OnNext(rows.ToArray());

    public void FailObservation<T>(Exception error) => Collection<T>().OnError(error);

    /// <summary>The next call to observe succeeds with these rows, as after a passing storage failure.</summary>
    public void RecoverObservation<T>(params T[] rows) => _collections[typeof(T)] = new BehaviorSubject<IEnumerable<T>>(rows.ToArray());

    public void SetInstance<T>(ReadModelKey key, T instance) where T : class => _keyed[(typeof(T), key)] = instance;

    public async Task<T> GetInstanceById<T>(ReadModelKey key, ReadModelSessionId? sessionId = null) =>
        (T)await GetInstanceById(typeof(T), key, sessionId);

    public Task<object> GetInstanceById(Type readModelType, ReadModelKey key, ReadModelSessionId? sessionId = null) =>
        sessionId is null
            ? Task.FromResult(_keyed.GetValueOrDefault((readModelType, key))!)
            : throw new NotSupportedException("Chronicle does not answer a session read of a missing record with null (#330). Read without a session.");

    public Task<IEnumerable<T>> GetInstances<T>(EventCount? eventCount = null)
    {
        if (eventCount is not null) throw new NotSupportedException();
        return Task.FromResult(Collection<T>().Value);
    }

    public ISubject<IEnumerable<T>> Observe<T>(Expression<Func<T, bool>>? filter = null)
    {
        var predicate = filter?.Compile();
        return Collection<T>().Select(rows => predicate is null ? rows : rows.Where(predicate).ToArray()).AsLiveQuery();
    }

    public Task Register() => throw new NotSupportedException();
    public Task Register<T>() => throw new NotSupportedException();
    public Task<IEnumerable<ReadModelSnapshot<T>>> GetSnapshotsById<T>(ReadModelKey key) => throw new NotSupportedException();
    public IObservable<ReadModelChangeset<T>> Watch<T>() => throw new NotSupportedException();
    public IReadModelWatcher<T> GetWatcherFor<T>() => throw new NotSupportedException();
    // Keyed rows are already committed; there is no replay session state to release.
    public Task DehydrateSession(ReadModelSessionId sessionId, Type readModelType, ReadModelKey key) => Task.CompletedTask;
    public Task<T> Release<T>(T instance) => throw new NotSupportedException();
    public Task<IEnumerable<T>> Release<T>(IEnumerable<T> instances) => throw new NotSupportedException();

    BehaviorSubject<IEnumerable<T>> Collection<T>() =>
        (BehaviorSubject<IEnumerable<T>>)_collections.GetOrAdd(typeof(T), static _ => new BehaviorSubject<IEnumerable<T>>([]));
}
