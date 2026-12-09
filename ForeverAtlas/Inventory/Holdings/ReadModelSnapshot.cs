using System.Linq.Expressions;
using System.Reactive.Linq;

namespace ForeverAtlas.Inventory.Holdings;

/// <summary>
/// Reads the current collection of a Chronicle read model once. Computed queries use it so they see what
/// Chronicle has stored, without depending on the EF notifier that cannot see Chronicle's writes (ADR 0004).
/// </summary>
/// <remarks>
/// The read is a single request to the materialized store. Taking the first emission of an observation instead
/// opens a server stream per read and resets it; the kernel keeps finishing those streams after the reset, so a
/// page that reads many collections makes Kestrel refuse new streams on the shared connection (ENHANCE_YOUR_CALM).
/// Test scenarios have no materialized store, so there the read falls back to the first emission of an observation.
/// </remarks>
public static class ReadModelSnapshot
{
    static readonly TimeSpan _wait = TimeSpan.FromSeconds(15);

    public static async Task<IReadOnlyList<TReadModel>> Current<TReadModel>(
        this IReadModels readModels,
        Expression<Func<TReadModel, bool>>? filter = null)
    {
        IEnumerable<TReadModel> instances;
        try
        {
            instances = await readModels.Materialized
                .GetInstances<TReadModel>(InstanceCountToSkip.Zero, InstanceCount.Unlimited)
                .WaitAsync(_wait);
        }
        catch (NotSupportedException)
        {
            return [.. await readModels.Observe(filter).FirstAsync().Timeout(_wait)];
        }

        return filter is null ? [.. instances] : [.. instances.Where(filter.Compile())];
    }
}
