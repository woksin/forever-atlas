using System.Text.Json.Serialization;
using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Farming.Routes.ListingAuthored;
using ForeverAtlas.Farming.Routes.SavingAuthored;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Farming.Routes.ImportingFile;

[Command]
public record ImportFarmRouteFile(WorkspaceId WorkspaceId,
    [property: JsonConverter(typeof(AuthoredFarmRouteIdJsonConverter))] FarmRouteId? RouteId,
    FarmRouteVersionId? VersionId, [property: NotAudited] string Content)
    : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<FarmRouteVersionSaved, ValidationResult> Provide(WorkspaceContents? workspace, AuthoredFarmRouteBook? book)
    {
        if (book?.Find(FarmRouteId.ToAuthoredGuid(RouteId)) is not null)
            return ValidationResult.Error("This import already has a route in this workspace.", [nameof(RouteId)]);
        return FarmRouteFile.Read(Content) is { } definition
            ? new SaveFarmRouteVersion(WorkspaceId, RouteId, VersionId, null, definition).Decide(workspace, book)
            : ValidationResult.Error("Choose a valid Forever Atlas route JSON file (up to 64 KiB).", [nameof(Content)]);
    }

    public FarmRouteVersionSaved Handle(FarmRouteVersionSaved saved) => saved;
}
