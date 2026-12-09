using System.Text.Json;
using Cratis.Json;
using ForeverAtlas.Farming.Routes.ImportingFile;
using ForeverAtlas.Farming.Routes.SavingAuthored;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Specs.Farming.Routes;

public class when_binding_authored_route_ids : Specification
{
    const string Route = """
        {"name":"Test route","gameBuild":"Test build","start":"Start","end":"End","zones":["Test zone"],"waypoints":[]}
        """;

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void should_emit_the_same_guids_from_the_existing_command_payload(bool import)
    {
        var workspace = new WorkspaceContents(WorkspaceId.New(), false, [], []);
        var routeId = Guid.NewGuid();
        var versionId = Guid.NewGuid();
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new ConceptAsJsonConverterFactory());
        var request = import
            ? JsonSerializer.Serialize(new
            {
                workspaceId = workspace.Id.Value,
                routeId = routeId.ToString("D").ToUpperInvariant(),
                versionId,
                content = $$"""{"schema":1,"route":{{Route}}}"""
            })
            : $$"""
                {"workspaceId":"{{workspace.Id.Value}}","routeId":"{{routeId.ToString("D").ToUpperInvariant()}}",
                 "versionId":"{{versionId}}","definition":{{Route}}}
                """;

        var result = import
            ? JsonSerializer.Deserialize<ImportFarmRouteFile>(request, options)!.Provide(workspace, null)
            : JsonSerializer.Deserialize<SaveFarmRouteVersion>(request, options)!.Provide(workspace, null);

        result.TryGetResult(out var saved).ShouldBeTrue();
        saved!.RouteId.ShouldEqual(routeId);
        saved.Version.Id.ShouldEqual(versionId);
    }

    [Fact]
    public void should_reject_a_non_guid_route_id_at_the_wire_boundary()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new ConceptAsJsonConverterFactory());

        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<SaveFarmRouteVersion>("""{"routeId":"catalog-route"}""", options));
    }
}
