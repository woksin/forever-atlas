using System.Text.Json.Nodes;
using Cratis.Chronicle.Compliance;
using Cratis.Chronicle.Confidentiality;
using Cratis.Chronicle.Schemas;
using Cratis.Serialization;
using ForeverAtlas.Farming.Routes.SavingAuthored;

namespace ForeverAtlas.Specs.Farming.Routes.SavingAuthored.for_FarmRouteHistoryRestored;

public class when_comparing_the_stored_event_schema : Specification
{
    JsonSchema _stored = null!;
    JsonSchema _incoming = null!;

    void Establish()
    {
        var generator = new JsonSchemaGenerator(Substitute.For<IComplianceMetadataResolver>(),
            Substitute.For<ISecurityMetadataResolver>(), new CamelCaseNamingPolicy());
        _stored = generator.Generate(typeof(Original.FarmRouteHistoryRestored));
        _incoming = generator.Generate(typeof(FarmRouteHistoryRestored));
    }

    [Fact]
    public void should_be_additive_to_the_stored_schema() =>
        SchemaEvolution.Classify(_stored, _incoming).ShouldEqual(SchemaEvolutionKind.Additive);

    [Fact]
    public void should_keep_the_nested_route_schema_unchanged() =>
        JsonNode.DeepEquals(RouteSchema(_stored), RouteSchema(_incoming)).ShouldBeTrue();

    static JsonObject RouteSchema(JsonSchema schema) => JsonNode.Parse(schema.ToJson())!["properties"]!["route"]!.AsObject();

    // Independent snapshot of the payload declarations before B-606 (9663d7da), including schema titles.
    internal static class Original
    {
        public record FarmRouteHistoryRestored(AuthoredFarmRoute Route);
        public record AuthoredFarmRoute(Guid Id, Guid? CurrentVersionId, FarmRouteVersion[] Versions);
        public record FarmRouteVersion(Guid Id, FarmRouteDefinition Definition);
        public record FarmRouteDefinition(string Name, string GameBuild, string Start, string End, string[] Zones, string[] Waypoints,
            int? RequiredLevel, string? Gear, string? Spec, string? Professions, string? Prerequisites, int? LockoutCap,
            int? EstimatedMinutes, string? RiskNotes, FarmRouteCandidate? Candidate);
        public record FarmRouteCandidate(string Source, string MeasuredOn, long? CopperPerHour, string? Conditions);
    }
}
