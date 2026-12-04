namespace ForeverAtlas.Market;

/// <summary>
/// The parts that make a market comparable with itself only: region, ruleset and auction house (faction).
/// </summary>
public record MarketScope(string Region, string Ruleset, string House)
{
    public MarketKey Key => MarketKey.For(Region, Ruleset, House);
}
