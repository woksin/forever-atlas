using System.Reactive;
using System.Reactive.Linq;

namespace ForeverAtlas;

/// <summary>
/// Turns a derived observable into the subject shape Arc exposes as an observable query.
/// </summary>
static class LiveQueries
{
    /// <summary>
    /// Wraps a read-only observable. Subscribing subscribes the source; unsubscribing releases it.
    /// </summary>
    /// <typeparam name="T">Type of the emitted view.</typeparam>
    /// <param name="source">The derived observable, typically a mapped <c>IReadModels.Observe</c>.</param>
    /// <returns>A subject that ignores writes and forwards the source.</returns>
    public static ISubject<T> AsLiveQuery<T>(this IObservable<T> source) =>
        System.Reactive.Subjects.Subject.Create<T>(Observer.Create<T>(_ => { }), source);

    /// <summary>Keep successful parts of a composite read when one source fails. Null is unavailable, not empty.</summary>
    internal static IObservable<T?> OrUnavailable<T>(this IObservable<T> source) where T : class =>
        source.Select(value => (T?)value).Catch(Observable.Return<T?>(null));
}
