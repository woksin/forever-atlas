namespace ForeverAtlas.Market.Providers.Fixture;

/// <summary>
/// Generates the synthetic ask book of one item at one time slot. Pure and deterministic: the same input always gives the same book.
/// </summary>
public static class FixtureSeries
{
    // Share of slots in which the synthetic provider returns nothing at all (a coverage gap, not an empty house).
    const double GapRate = 0.035;

    // Share of slots with a single underpriced unit in front of the book.
    const double CheapListingRate = 0.05;

    public static ObservedSnapshot? Snapshot(FixtureItem item, int marketSeed, long slot, DateTimeOffset observedAt, bool includeDepth)
    {
        var random = new SlotRandom(item.ItemId, marketSeed, slot);
        if (random.Next() < GapRate && !includeDepth)
        {
            return null;
        }

        if (random.Next() < item.EmptyRate)
        {
            return new(observedAt, null, null, 0, 0, includeDepth ? Array.Empty<DepthLevel>() : null);
        }

        var levels = Book(item, marketSeed, slot, random);
        var quantity = levels.Sum(level => level.Quantity);
        return new(
            observedAt,
            levels[0].UnitPriceCopper,
            WeightedMedian(levels, quantity),
            levels.Sum(level => level.Listings),
            quantity,
            includeDepth ? levels : null);
    }

    static List<DepthLevel> Book(FixtureItem item, int marketSeed, long slot, SlotRandom random)
    {
        var hours = slot * FixtureMarketProvider.SnapshotIntervalHours;
        var itemPhase = new SlotRandom(item.ItemId, marketSeed, 0);
        var houseFactor = 0.92 + (itemPhase.Next() * 0.2);
        var weekly = 0.09 * Math.Sin((2 * Math.PI * hours / 168) + (itemPhase.Next() * 2 * Math.PI));
        var daily = 0.035 * Math.Sin((2 * Math.PI * hours / 24) + (itemPhase.Next() * 2 * Math.PI));
        var slow = 0.14 * Math.Sin((2 * Math.PI * hours / 720) + (itemPhase.Next() * 2 * Math.PI));
        var noise = (random.Next() - 0.5) * 0.06;
        var center = item.BaseCopper * houseFactor * (1 + weekly + daily + slow + noise);

        var levelCount = 3 + (int)(random.Next() * 5);
        var levels = new List<DepthLevel>(levelCount + 1);
        var previous = 0L;
        if (random.Next() < CheapListingRate)
        {
            previous = Math.Max(1, (long)Math.Round(center * 0.6));
            levels.Add(new(previous, 1, 1));
        }

        for (var level = 0; level < levelCount; level++)
        {
            var price = Math.Max(previous + 1, (long)Math.Round(center * (0.95 + (0.028 * level) + (random.Next() * 0.012))));
            var quantity = Math.Max(1, (long)Math.Round(item.TypicalQuantity * (0.4 + (random.Next() * 1.2))));
            var listings = (int)Math.Max(1, Math.Min(quantity, 1 + (long)(random.Next() * 4)));
            levels.Add(new(price, quantity, listings));
            previous = price;
        }

        return levels;
    }

    static long WeightedMedian(List<DepthLevel> levels, long quantity)
    {
        var half = (quantity + 1) / 2;
        var seen = 0L;
        foreach (var level in levels)
        {
            seen += level.Quantity;
            if (seen >= half)
            {
                return level.UnitPriceCopper;
            }
        }

        return levels[^1].UnitPriceCopper;
    }

    /// <summary>SplitMix64 seeded from item, market and slot. Stable across processes, unlike <see cref="Random"/> with a hash seed.</summary>
    struct SlotRandom(int itemId, int marketSeed, long slot)
    {
        ulong _state = unchecked(((ulong)itemId * 0x9E3779B97F4A7C15UL) ^ ((ulong)marketSeed * 0xC2B2AE3D27D4EB4FUL) ^ ((ulong)slot * 0x165667B19E3779F9UL));

        public double Next()
        {
            unchecked
            {
                _state += 0x9E3779B97F4A7C15UL;
                var z = _state;
                z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                z ^= z >> 31;
                return (z >> 11) / (double)(1UL << 53);
            }
        }
    }
}
