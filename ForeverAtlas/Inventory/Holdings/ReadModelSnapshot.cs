using System.Linq.Expressions;
using System.Reactive.Linq;

namespace ForeverAtlas.Inventory.Holdings;

/// <summary>
/// Reads the current collection of a Chronicle read model once. Computed queries use it so they see what
/// Chronicle has stored, without depending on the EF notifier that cannot see Chronicle's writes (ADR 0004).
/// </summary>
public static class ReadModelSnapshot
{
    static readonly TimeSpan _wait = TimeSpan.FromSeconds(15);

    public static async Task<IReadOnlyList<TReadModel>> Current<TReadModel>(
        this IReadModels readModels,
        Expression<Func<TReadModel, bool>>? filter = null) =>
        [.. await readModels.Observe(filter).FirstAsync().Timeout(_wait)];
}
