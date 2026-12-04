namespace ForeverAtlas.Farming;

public record FarmRouteId(string Value) : ConceptAs<string>(Value)
{
    public static implicit operator FarmRouteId(string value) => new(value);
}
