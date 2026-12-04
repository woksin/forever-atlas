using System.Globalization;

namespace ForeverAtlas.Market;

/// <summary>
/// Identity of one item in one market scope. The stream of snapshot observations for that pair.
/// </summary>
public record MarketItemId(Guid Value) : EventSourceId<Guid>(Value)
{
    public static readonly MarketItemId NotSet = new(Guid.Empty);

    public static MarketItemId For(MarketKey marketKey, int itemId) =>
        new(MarketIdentifier.For("item", marketKey.Value, itemId.ToString(CultureInfo.InvariantCulture)));

    public static implicit operator MarketItemId(Guid value) => new(value);
}
