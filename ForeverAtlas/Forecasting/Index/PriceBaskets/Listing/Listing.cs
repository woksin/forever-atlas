using System.Reactive.Linq;
using Microsoft.Extensions.Options;

namespace ForeverAtlas.Forecasting.Index.PriceBaskets.Listing;

/// <summary>
/// One published version of a basket, exactly as the index of that version is computed.
/// </summary>
public record PriceBasketVersion(
    int Version,
    IEnumerable<BasketItem> Items,
    DateTimeOffset BasePeriodStart,
    DateTimeOffset BasePeriodEnd,
    MissingDataPolicy Policy,
    DateTimeOffset DefinedAt);

/// <summary>
/// A basket with every published version. The latest version is the one shown first.
/// </summary>
[ReadModel]
public record PriceBasket(BasketId Id, string Name, int LatestVersion, IEnumerable<PriceBasketVersion> Versions)
{
    public bool IsBuiltIn { get; init; }

    public int? PreferredVersion { get; init; }

    public static ISubject<IEnumerable<PriceBasket>> AllPriceBaskets(IReadModels readModels, IOptions<DefaultPriceBasketOptions> options) =>
        readModels.Observe<PriceBasket>(null).Select(baskets => WithDefault(baskets, options.Value)).AsLiveQuery();

    static IEnumerable<PriceBasket> WithDefault(IEnumerable<PriceBasket> baskets, DefaultPriceBasketOptions options)
    {
        var available = baskets.Where(basket => basket.Id != DefaultPriceBasket.Id).Prepend(DefaultPriceBasket.BuiltIn).ToArray();
        var preferred = available.FirstOrDefault(basket => basket.Id.Value == options.BasketId &&
            basket.Versions.Any(version => version.Version == options.Version));
        return preferred is null
            ? available
            : available.Where(basket => basket.Id != preferred.Id).Prepend(preferred with { PreferredVersion = options.Version });
    }

    public static PriceBasket Reduce(PriceBasketDefined defined, PriceBasket? current, EventContext context)
    {
        if (current?.Versions.Any(version => version.Version == defined.Version) == true) return current;

        var version = new PriceBasketVersion(defined.Version, defined.Items, defined.BasePeriodStart, defined.BasePeriodEnd, defined.Policy, context.Occurred);
        return current is null
            ? new(new BasketId(Guid.Parse(context.EventSourceId.Value)), defined.Name, defined.Version, [version])
            : current with
            {
                Name = defined.Name,
                LatestVersion = Math.Max(current.LatestVersion, defined.Version),
                Versions = [.. current.Versions, version]
            };
    }
}
