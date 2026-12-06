using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;

namespace ForeverAtlas.Farming.Routes.PreviewingFile;

[Command]
public record PreviewFarmRouteFile([property: NotAudited] string Content)
{
    public Result<FarmRouteDefinition, ValidationResult> Provide() => FarmRouteFile.Read(Content) is { } definition
        ? definition : ValidationResult.Error("Choose a valid Forever Atlas route JSON file (up to 64 KiB).", [nameof(Content)]);

    public FarmRouteDefinition Handle(FarmRouteDefinition preview) => preview;
}
