namespace ForeverAtlas.Market;

/// <summary>Identifies a market in a provider's own namespace, not a canonical Atlas market scope.</summary>
public record ProviderMarketKey(string Value) : ConceptAs<string>(Value);
