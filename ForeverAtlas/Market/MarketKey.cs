namespace ForeverAtlas.Market;

/// <summary>
/// Canonical identity of one market scope: region, ruleset and auction house (faction). Prices from different keys are never joined.
/// </summary>
public record MarketKey(string Value) : ConceptAs<string>(Value)
{
    public static readonly MarketKey NotSet = new(string.Empty);

    public static implicit operator MarketKey(string value) => new(value);

    public static MarketKey For(string region, string ruleset, string house) =>
        new($"{Normalize(region)}/{Normalize(ruleset)}/{Normalize(house)}");

    static string Normalize(string part) => part.Trim().ToLowerInvariant().Replace('/', '-').Replace(' ', '-');
}
