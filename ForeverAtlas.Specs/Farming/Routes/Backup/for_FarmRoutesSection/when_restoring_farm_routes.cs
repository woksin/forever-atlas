using System.Text.Json;
using ForeverAtlas.Farming.Routes.Backup;
using ForeverAtlas.Farming.Routes.SavingAuthored;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Specs.Farming.Routes.Backup.for_FarmRoutesSection;

public class when_restoring_farm_routes : Specification
{
    const string Suffix = "is not something Forever Atlas would have exported, so nothing was imported.";
    const string RouteId = "0c0c0c0c-0000-4000-8000-000000000001";
    const string VersionId = "0c0c0c0c-0000-4000-8000-000000000002";

    static string Route(string route, string version, string rangeFields = "") =>
        $$$"""[{"id":"{{{route}}}","currentVersionId":"{{{version}}}","versions":[{"id":"{{{version}}}","definition":{"name":"Loop","gameBuild":"1.15","start":"A","end":"B","zones":["Z"],"waypoints":[]{{{rangeFields}}}}}]}]""";

    static JsonElement Json(string text) => JsonDocument.Parse(text).RootElement;

    static BackupSectionPlan Plan(string routes, string? live = null) => new FarmRoutesSection(null!).Restore(Json(routes),
        new BackupRestoreContext
        {
            Character = _ => null, Workspace = WorkspaceId.New(), IsMerge = live is not null, Live = live is null ? null : Json(live)
        });

    [Fact]
    public void should_publish_each_restored_version_against_its_route() =>
        Plan(Route(RouteId, VersionId)).Published.ShouldEqual(new Dictionary<string, string> { [VersionId] = RouteId });

    [Fact]
    public void should_restore_one_event_per_route() => Plan(Route(RouteId, VersionId)).Events.Count.ShouldEqual(1);

    [Theory]
    [InlineData("", null, null)]
    [InlineData("\"creatureLevelMin\":1,\"creatureLevelMax\":255", 1, 255)]
    public void should_restore_the_route_with_or_without_creature_levels(string rangeFields, int? minimum, int? maximum)
    {
        var fields = rangeFields.Length == 0 ? "" : "," + rangeFields;
        var restored = (FarmRouteHistoryRestored)Plan(Route(RouteId, VersionId, fields)).Events.Single().Event;
        var definition = restored.Route.Versions.Single().Definition;
        (definition.CreatureLevelMin, definition.CreatureLevelMax).ShouldEqual((minimum, maximum));
    }

    [Fact]
    public void should_not_write_a_route_the_destination_already_holds() =>
        Plan(Route(RouteId, VersionId), Route(RouteId, VersionId)).Events.Count.ShouldEqual(0);

    [Fact]
    public void should_still_publish_the_identical_version_the_destination_holds() =>
        Plan(Route(RouteId, VersionId), Route(RouteId, VersionId)).Published.ShouldEqual(new Dictionary<string, string> { [VersionId] = RouteId });

    [Fact]
    public void should_not_write_a_route_whose_version_is_held_under_another_route() =>
        Plan(Route("0c0c0c0c-0000-4000-8000-000000000003", VersionId), Route(RouteId, VersionId)).Events.Count.ShouldEqual(0);

    [Fact]
    public void should_refuse_an_invalid_route_with_the_legacy_text() =>
        Plan("""[{"id":"00000000-0000-0000-0000-000000000000","versions":[]}]""").Refusal.ShouldEqual("The farm routes section " + Suffix);

    [Fact]
    public void should_refuse_invalid_routes_in_the_typed_phase_with_the_legacy_text() =>
        new FarmRoutesSection(null!).Validate(Json("""[{"id":"00000000-0000-0000-0000-000000000000","versions":[]}]"""), BackupValidationPhase.Typed)
            .ShouldEqual("The file contains invalid or duplicate farm routes or versions.");

    [Fact]
    public void should_block_the_group_in_the_demo_workspace() =>
        new FarmRoutesSection(null!).IsBlocked("farmRoutes", new BackupPreviewSide { DestinationIsDemo = true }).ShouldBeTrue();
}
