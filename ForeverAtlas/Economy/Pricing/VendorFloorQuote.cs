namespace ForeverAtlas.Economy.Pricing;

/// <summary>A vendor sell price, not an ask, purchase cost or realized sale.</summary>
public record VendorFloorQuote(int ItemId, long UnitCopper, DateTimeOffset? ObservedAt, string Source, bool IsFixture)
{
    // The UI receives copper as JavaScript numbers. Leave unrepresentable totals unknown.
    internal const long MaxSafeCopper = 9007199254740991;

    public long? TotalFor(long quantity) =>
        quantity > 0 && UnitCopper >= 0 && UnitCopper <= MaxSafeCopper / quantity ? UnitCopper * quantity : null;
}
