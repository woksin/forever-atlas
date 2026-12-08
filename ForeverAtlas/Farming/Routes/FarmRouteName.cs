namespace ForeverAtlas.Farming.Routes;

/// <summary>The name an authored farm route's version gives the route.</summary>
/// <param name="Value">The name.</param>
public record FarmRouteName(string Value) : ConceptAs<string>(Value);
