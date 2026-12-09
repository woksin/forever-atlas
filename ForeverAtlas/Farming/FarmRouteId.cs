namespace ForeverAtlas.Farming;

public record FarmRouteId(string Value) : ConceptAs<string>(Value)
{
    public static implicit operator FarmRouteId(string value) => new(value);

    internal static Guid ToAuthoredGuid(FarmRouteId? routeId) =>
        Guid.TryParseExact(routeId?.Value, "D", out var id) ? id : Guid.Empty;
}
