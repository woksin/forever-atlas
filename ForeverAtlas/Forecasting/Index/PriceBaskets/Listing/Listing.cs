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
    public static ISubject<IEnumerable<PriceBasket>> AllPriceBaskets(IReadModels readModels) =>
        readModels.Observe<PriceBasket>(null);

    public static PriceBasket Reduce(PriceBasketDefined defined, PriceBasket? current, EventContext context)
    {
        var version = new PriceBasketVersion(defined.Version, defined.Items, defined.BasePeriodStart, defined.BasePeriodEnd, defined.Policy, context.Occurred);
        return current is null
            ? new(new BasketId(Guid.Parse(context.EventSourceId.Value)), defined.Name, defined.Version, [version])
            : current with
            {
                Name = defined.Name,
                LatestVersion = Math.Max(current.LatestVersion, defined.Version),
                Versions = [.. current.Versions.Where(existing => existing.Version != defined.Version), version]
            };
    }
}
