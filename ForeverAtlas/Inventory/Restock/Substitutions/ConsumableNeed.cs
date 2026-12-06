namespace ForeverAtlas.Inventory.Restock.Substitutions;

public record ConsumableMemberStock(int ItemId, long? ObservedQuantity);

/// <summary>Observed quantities are not reservations; a missing shortfall is not zero.</summary>
public record ConsumableNeed(ConsumableGroup Group, long Target, ConsumableMemberStock[] Members,
    long? ObservedQuantity, long? Shortfall, DateTimeOffset? StockObservedAt)
{
    public bool StockIsStale { get; init; }

    public long? FreshUsableQuantity { get; init; }

    internal static long? Observed(IEnumerable<ConsumableMemberStock> members)
    {
        var known = members.Select(member => member.ObservedQuantity).OfType<long>().ToArray();
        return known.Length > 0 ? known.Sum() : null;
    }
}
