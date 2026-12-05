using ForeverAtlas.Forecasting.Index.PriceBaskets.Listing;

namespace ForeverAtlas.Forecasting.Index.PriceBaskets;

/// <summary>The administrator may designate a different published basket/version without editing a definition.</summary>
public sealed class DefaultPriceBasketOptions
{
    public Guid BasketId { get; set; } = DefaultPriceBasket.Id.Value;

    public int Version { get; set; } = 1;
}

internal static class DefaultPriceBasket
{
    internal static readonly BasketId Id = new(new Guid("5936c140-b026-4ab9-be88-18224761f267"));

    // Published definitions are append-only; introducing a new base or changing any line requires a new version.
    static readonly DateTimeOffset _novemberStart = new(2026, 11, 23, 0, 0, 0, TimeSpan.Zero);
    static readonly DateTimeOffset _novemberEnd = new(2026, 11, 29, 23, 59, 59, TimeSpan.Zero);

    internal static PriceBasket BuiltIn { get; } = new(Id, "Common materials", 1,
        [new(1, [new("item:2589", 1), new("item:2770", 1), new("item:2318", 1), new("item:2447", 1)],
            _novemberStart, _novemberEnd, MissingDataPolicy.SuppressPoint, _novemberEnd)]) { IsBuiltIn = true };
}
