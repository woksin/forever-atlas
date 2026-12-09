namespace ForeverAtlas.Farming.Routes;

public record FarmRouteVersionId(Guid Value) : ConceptAs<Guid>(Value)
{
    internal static Guid ToGuid(FarmRouteVersionId? versionId) => versionId?.Value ?? Guid.Empty;
}
